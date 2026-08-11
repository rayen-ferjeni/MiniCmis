using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace CmisWorkbench.Services
{
    public class CmisCreateService
    {
        private readonly HttpClient _httpClient;

        public CmisCreateService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string> CreateFolderAsync(string parentId, string name)
        {
            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("cmisaction", "createFolder"),
                new KeyValuePair<string, string>("propertyId[0]", "cmis:name"),
                new KeyValuePair<string, string>("propertyValue[0]", name)
            });

            var response = await _httpClient.PostAsync($"https://localhost:7223/root?objectId={parentId}", content);
            return await response.Content.ReadAsStringAsync();
        }

        public async Task<string> CreateDocumentAsync(string parentId, string name, string typeId, byte[] fileBytes, string fileName)
        {
            using var form = new MultipartFormDataContent();

            form.Add(new StringContent("createDocument"), "cmisaction");
            form.Add(new StringContent("cmis:name"), "propertyId[0]");
            form.Add(new StringContent(name), "propertyValue[0]");
            form.Add(new StringContent("cmis:objectTypeId"), "propertyId[1]");
            form.Add(new StringContent(typeId), "propertyValue[1]");

            var fileContent = new ByteArrayContent(fileBytes);
            form.Add(fileContent, "file", fileName);

            var response = await _httpClient.PostAsync($"https://localhost:7223/root?objectId={parentId}", form);
            return await response.Content.ReadAsStringAsync();
        }
    }
}