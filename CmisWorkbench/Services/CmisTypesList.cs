using MiniCmis.Domain.Models.Dto;
using System.Text.Json;

namespace CmisWorkbench.Services
{
    public class CmisTypesList
    {
        private readonly HttpClient _httpClient;

        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public CmisTypesList(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<TypeDefinitionDto?> GetTypeDefinitionAsync(string typeId)
        {
            var response = await _httpClient.GetAsync($"https://localhost:7223/repo?cmisselector=typeDefinition&typeId={typeId}");
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<TypeDefinitionDto>(json, Options);
        }

        public async Task<List<string>> GetTypeChildrenAsync(string typeId)
        {
            var response = await _httpClient.GetAsync($"https://localhost:7223/repo?cmisselector=typeChildren&typeId={typeId}");
            var json = await response.Content.ReadAsStringAsync();

            var result = new List<string>();
            using var document = JsonDocument.Parse(json);

            if (document.RootElement.TryGetProperty("types", out var types))
            {
                foreach (var t in types.EnumerateArray())
                {
                    if (t.TryGetProperty("id", out var idProp))
                        result.Add(idProp.GetString() ?? "");
                }
            }

            return result;
        }
    }
}