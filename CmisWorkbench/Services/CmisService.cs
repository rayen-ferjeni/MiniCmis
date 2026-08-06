using MiniCmis.Domain.Models.Dto;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
namespace CmisWorkbench.Services
{
    public class CmisService
    {
        private readonly HttpClient _httpClient;
        public CmisService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        public async Task<QueryResult> ExecuteQueryAsync(string query)
        {

            var content = new FormUrlEncodedContent(new[]
                {
                new KeyValuePair<string, string>("statement", query)
            });
            var response = await _httpClient.PostAsync("https://localhost:7223/repo", content);

            var json = await response.Content.ReadAsStringAsync();

            return System.Text.Json.JsonSerializer.Deserialize<QueryResult>(json);
        }




    }
}

