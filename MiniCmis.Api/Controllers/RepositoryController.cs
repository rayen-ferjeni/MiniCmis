using Microsoft.AspNetCore.Mvc;

namespace MiniCmis.Api.Controllers;

[ApiController]
[Route("browser")]
public class RepositoryController : ControllerBase
{
    [HttpGet]
    public IActionResult GetRepositories()
    {
        var repoUrl = $"{Request.Scheme}://{Request.Host}/repo";
        var rootUrl = $"{Request.Scheme}://{Request.Host}/root";

        var result = new Dictionary<string, object>
        {
            ["mini-cmis-repo"] = new
            {
                repositoryId = "mini-cmis-repo",
                repositoryUrl = repoUrl,
                rootFolderUrl = rootUrl,
                rootFolderId = "folder-root"
            }
        };

        return Ok(result);
    }

}
