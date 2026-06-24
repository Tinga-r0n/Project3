using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RaffleWebApi.Controllers.Module
{
    [ApiController]
    [Authorize(Policy = "ModuleAccess")]
    public abstract class SecureModuleControllerBase : ControllerBase
    {
    }
}