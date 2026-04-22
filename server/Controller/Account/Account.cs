using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace server.Controller.Account;

[ApiController]
[Authorize]
[Route("accounts")]
public class AccountController : ControllerBase
{
    [HttpGet]
    public async Task GetAllAccounts()
    {

    }
}