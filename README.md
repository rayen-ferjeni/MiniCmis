# MiniCMIS

Implémentation d'un serveur de gestion documentaire conforme au standard **CMIS** (Content Management Interoperability Services), avec une interface d'administration développée en Blazor WebAssembly.

Projet réalisé dans le cadre d'un stage d'été chez **CODINBEST**.

---

## Sommaire

- [Aperçu](#aperçu)
- [Architecture](#architecture)
- [Modèle de données](#modèle-de-données)
- [Prérequis](#prérequis)
- [Installation](#installation)
- [Lancer avec Docker](#lancer-avec-docker)
- [Endpoints de l'API](#endpoints-de-lapi)
- [Interface CmisWorkbench](#interface-cmisworkbench)
- [Tests](#tests)
- [Limitations connues](#limitations-connues)
- [Technologies utilisées](#technologies-utilisées)

---

## Aperçu

CMIS est une norme définissant un protocole commun permettant à n'importe quel client de communiquer avec un serveur de gestion documentaire, indépendamment de son implémentation. **MiniCMIS** implémente le **Browser Binding** de CMIS (échanges HTTP/JSON) et expose 11 endpoints couvrant :

- la découverte du dépôt,
- le catalogue des types de documents et leurs propriétés (avec héritage),
- la navigation dans l'arborescence documentaire,
- la création, modification, déplacement et suppression d'objets,
- l'upload et le téléchargement de fichiers,
- la recherche via une syntaxe CMIS-SQL restreinte.

---

## Architecture

Le projet est organisé en trois modules .NET :

```
MiniCmis.sln
├── MiniCmis.Api/          → API ASP.NET Core exposant les endpoints CMIS
├── MiniCmis.Domain/       → Entités et DTOs partagés entre l'API et le client
└── CmisWorkbench/         → Interface d'administration en Blazor WebAssembly
```

### MiniCmis.Api

| Contrôleur | Route | Responsabilité |
|---|---|---|
| `RepositoryController` | `/browser` | Point d'entrée, découverte du dépôt |
| `TypesController` | `/repo` | Catalogue des types et leurs propriétés |
| `ObjectsController` | `/root` | CRUD sur les documents et dossiers |
| `QueryController` | `/repo` | Recherche CMIS-SQL |

### CmisWorkbench

| Page | Route | Fonction |
|---|---|---|
| Home | `/` | Tableau de bord et navigation |
| Types List | `/types-list` | Liste des sous-types d'un type parent |
| Type Definition | `/type-definition` | Détail des propriétés d'un type |
| Créer | `/create` | Création de dossiers et documents |
| Explorer | `/explorer` | Navigation, renommage, déplacement, suppression |
| Requête SQL | `/sql-query` | Exécution de recherches CMIS-SQL |

Chaque page s'appuie sur un service HTTP dédié (`CmisTypesList`, `CmisCreateService`, `CmisExplorerService`, `CmisService`), enregistré via `AddHttpClient<T>` avec l'URL de base de l'API.

---

## Modèle de données

La base de données PostgreSQL suit un modèle **Entity-Attribute-Value (EAV)**, permettant de déclarer de nouveaux types documentaires sans jamais modifier le schéma relationnel.

```
ObjectTypes            → catalogue des types (avec héritage via ParentTypeId)
PropertyDefinitions    → propriétés déclarées pour chaque type
CmisObjects            → documents et dossiers réels (arborescence via ParentFolderId)
ObjectProperties       → valeurs des propriétés métier (toujours stockées en texte)
```

Deux auto-références nécessitent une configuration explicite dans `MiniCmisDbContext.OnModelCreating` :
- `ObjectType.ParentTypeId` (héritage entre types)
- `CmisObject.ParentFolderId` (arborescence documentaire)

Une contrainte d'unicité est appliquée sur `(ObjectProperty.ObjectId, ObjectProperty.PropertyDefId)`, garantissant qu'un objet ne peut avoir qu'une seule valeur par propriété.

---

## Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download) 
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) 
- [PostgreSQL](https://www.postgresql.org/download/) 
- [Postman](https://www.postman.com/)

---

## Installation

### 1. Cloner le dépôt

```bash
git clone https://github.com/rayen-ferjeni/MiniCmis.git
cd MiniCmis
```

### 2. Configurer la base de données

Créer une base PostgreSQL nommée `minicmis_db`, puis renseigner la chaîne de connexion dans `MiniCmis.Api/appsettings.json` :

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=minicmis_db;Username=postgres;Password=VOTRE_MOT_DE_PASSE"
  }
}
```

### 3. Appliquer les migrations

```bash
dotnet ef database update --project MiniCmis.Api --startup-project MiniCmis.Api
```

### 4. Lancer l'API

```bash
cd MiniCmis.Api
dotnet run
```

L'API démarre par défaut sur `https://localhost:7223`. Des données de test (types `cmis:document`, `cmis:folder`, `Contract`, dossier racine) sont automatiquement insérées au premier démarrage.

### 5. Lancer l'interface CmisWorkbench

```bash
cd CmisWorkbench
dotnet run
```

Vérifier que l'URL de base configurée dans `CmisWorkbench/Program.cs` correspond bien au port de l'API :

```csharp
builder.Services.AddHttpClient<CmisExplorerService>(client =>
{
    client.BaseAddress = new Uri("https://localhost:7223/");
});
```

---
---

## Lancer avec Docker

Une seule commande lance PostgreSQL, l'API et l'interface.

```bash
# Linux / macOS
cp docker/.env.example docker/.env
# Windows (CMD)
copy docker\.env.example docker\.env
```

Modifier `POSTGRES_PASSWORD` dans `docker/.env`, puis :

```bash
docker compose -f docker/docker-compose.yml up --build
```

| Service | URL |
|---|---|
| Interface CmisWorkbench | http://localhost:8081 |
| API | http://localhost:8080 |

Au premier démarrage, l'API crée les tables (`EnsureCreated`) et insère les types de base. Les volumes `pgdata` et `filestore` conservent la base et les fichiers.

| Fichier | Rôle |
|---|---|
| `docker/Dockerfile.api` | Image de l'API (build .NET 10, puis runtime) |
| `docker/Dockerfile.workbench` | Build Blazor WebAssembly servi par Nginx |
| `docker/docker-compose.yml` | Orchestration : PostgreSQL, API, Workbench |
| `docker/.env.example` | Modèle des variables (le `.env` reste local) |

L'adresse de l'API côté Blazor est lue dans `CmisWorkbench/wwwroot/appsettings.json` (`appsettings.Development.json` pour Visual Studio).

## Endpoints de l'API

| # | Endpoint | Méthode | Paramètres principaux |
|---|---|---|---|
| 1 | `getRepositories` | GET | `/browser` |
| 2 | `typeChildren` | GET | `/repo?cmisselector=typeChildren&typeId=...` |
| 3 | `typeDefinition` | GET | `/repo?cmisselector=typeDefinition&typeId=...` |
| 4 | `object` | GET | `/root?objectId=...&cmisselector=object` |
| 5 | `children` / `parents` | GET | `/root?objectId=...&cmisselector=children\|parents` |
| 6 | `createFolder` | POST | `cmisaction=createFolder`, `propertyId[]`, `propertyValue[]` |
| 7 | `createDocument` | POST (multipart) | `cmisaction=createDocument`, `file`, `propertyId[]`, `propertyValue[]` |
| 8 | `content` | GET | `/root?objectId=...&cmisselector=content` |
| 9 | `update` | POST | `cmisaction=update`, `propertyId[]`, `propertyValue[]` |
| 10 | `move` / `delete` / `deleteTree` | POST | `cmisaction=move\|delete\|deleteTree` |
| 11 | `query` | POST | `/repo`, `statement=SELECT * FROM Type WHERE ...` |

### Exemple de requête `query`

```
POST https://localhost:7223/repo
Content-Type: application/x-www-form-urlencoded

statement=SELECT * FROM Contract WHERE Amount > 1000 AND ContractRef = 'CNT-002'
```

Le moteur de recherche convertit explicitement les valeurs selon leur `DataType` déclaré (`decimal`, `string`...) avant comparaison, afin d'éviter une comparaison lexicographique incorrecte des valeurs numériques stockées en texte.

---

## Tests

Une collection Postman couvrant les 11 endpoints est recommandée pour valider le comportement de l'API. Le projet `MiniCmis.Tests` (xUnit + EF Core InMemory) est présent dans la solution mais non encore exploité.

Le serveur a également été testé avec [Apache Chemistry CMIS Workbench](https://chemistry.apache.org/java/developing/tools/dev-tools-workbench.html), un outil de validation de conformité stricte au standard CMIS.

---

## Limitations connues

- La logique métier est actuellement implémentée directement dans les contrôleurs, sans couche de service séparée.
- Le parseur `query` prend en charge un sous-ensemble de CMIS-SQL : une seule table, conditions combinées uniquement par `AND`, opérateurs `>`, `<`, `=`.
- La conformité complète au standard CMIS (`succinctProperties`, `allowableActions`, structure ACL) n'est que partiellement implémentée.
- L'endpoint `move` est disponible côté API et côté service Blazor, mais n'est pas encore exposé dans l'interface Explorer.
- Aucun mécanisme d'authentification n'est mis en place.
- Dans Docker, le schéma est créé par `EnsureCreated` ; en développement local, les migrations EF Core restent utilisées.

---

## Technologies utilisées

| Catégorie | Technologie |
|---|---|
| Backend | C#, ASP.NET Core |
| ORM | Entity Framework Core |
| Base de données | PostgreSQL |
| Frontend | Blazor WebAssembly, Bootstrap |
| Outils | Visual Studio, Docker, Postman, pgAdmin, GitHub, CMIS Workbench |

---

## Auteur

**Rayen Ferjeni** — Stage d'été, CODINBEST — Année universitaire 2025/2026
