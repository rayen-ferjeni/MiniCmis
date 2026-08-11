using MiniCmis.Domain.Models.Dto;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace CmisWorkbench.Services
{
    public class CmisService
    {
        private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

        private readonly HttpClient _httpClient;

        public CmisService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

       
        public async Task<QueryResult?> ExecuteQueryAsync(string query)
        {
            var json = await ExecuteQueryRawAsync(query);
            return JsonSerializer.Deserialize<QueryResult>(json);
        }

      
        public async Task<string> ExecuteQueryRawAsync(string query)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("statement", query)
            });

            var response = await _httpClient.PostAsync("https://localhost:7223/repo", content);
            var json = await response.Content.ReadAsStringAsync();

            try
            {
                using var document = JsonDocument.Parse(json);
                return JsonSerializer.Serialize(document.RootElement, IndentedJson);
            }
            catch (JsonException)
            {
                return json;
            }
        }

        internal async Task<TypeDefinitionDto?> GetTypeDefinitionAsync(string typeId)
        {
            throw new NotImplementedException();
        }
    }
}
