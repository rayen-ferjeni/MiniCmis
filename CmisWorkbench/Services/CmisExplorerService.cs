using MiniCmis.Domain.Models.Dto;
using System.Net.Http;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CmisWorkbench.Services
{
    public class CmisExplorerService
    {
        private readonly HttpClient _httpClient;

        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public CmisExplorerService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<CmisObjectResult?> GetObjectAsync(string objectId)
        {
            var response = await _httpClient.GetAsync($"https://localhost:7223/root?objectId={objectId}&cmisselector=object");
            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<CmisObjectResult>(json, Options);
        }

        public async Task<List<CmisObjectResult>> GetChildrenAsync(string folderId)
        {
            var response = await _httpClient.GetAsync($"https://localhost:7223/root?objectId={folderId}&cmisselector=children");
            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<CmisChildrenResult>(json, Options);
            return result?.Objects ?? new List<CmisObjectResult>();
        }

        public async Task<List<CmisObjectResult>> GetParentsAsync(string objectId)
        {
            var response = await _httpClient.GetAsync($"https://localhost:7223/root?objectId={objectId}&cmisselector=parents");
            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<CmisParentsResult>(json, Options);
            return result?.Parents ?? new List<CmisObjectResult>();
        }

        public async Task<string> DeleteAsync(string objectId, bool tree = false)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("cmisaction", tree ? "deleteTree" : "delete")
            });
            var response = await _httpClient.PostAsync($"https://localhost:7223/root?objectId={objectId}", content);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<string> UpdateNameAsync(string objectId, string newName)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("cmisaction", "update"),
                new KeyValuePair<string, string>("propertyId[0]", "cmis:name"),
                new KeyValuePair<string, string>("propertyValue[0]", newName)
            });
            var response = await _httpClient.PostAsync($"https://localhost:7223/root?objectId={objectId}", content);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<string> MoveAsync(string objectId, string targetFolderId)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("cmisaction", "move"),
                new KeyValuePair<string, string>("targetFolderId", targetFolderId)
            });
            var response = await _httpClient.PostAsync($"https://localhost:7223/root?objectId={objectId}", content);
            return await response.Content.ReadAsStringAsync();
        }
    }
}