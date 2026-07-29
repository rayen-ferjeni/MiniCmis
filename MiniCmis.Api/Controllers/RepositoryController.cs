using Microsoft.AspNetCore.Mvc;

namespace MiniCmis.Api.Controllers;

[ApiController]
[Route("browser")]
public class RepositoryController : ControllerBase
{
    [HttpGet]
    public IActionResult GetRepositories()
    {
        var baseUrl = $"{Request.Scheme}://{Request.Host}/browser/mini-cmis-repo";

        var result = new Dictionary<string, object>
        {
            ["mini-cmis-repo"] = new
            {
                repositoryId = "mini-cmis-repo",
                repositoryUrl = baseUrl,
                rootFolderUrl = $"{baseUrl}/root",
                rootFolderId = "folder-root"
            }
        };

        return Ok(result);
    }
}
