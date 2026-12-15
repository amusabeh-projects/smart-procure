using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartProcure.API.Controllers.Common;
using SmartProcure.Application.Interfaces.Organizations;
using SmartProcure.Domain.DTOs.OrganizationDTOs;
using SmartProcure.Shared.Enums;

namespace SmartProcure.API.Controllers
{
    public class OrganizationController : ApiController
    {
        private readonly IOrganizationService _organizationService;

        public OrganizationController(IOrganizationService organizationService)
        {
            _organizationService = organizationService;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
            => HandleResponse(await _organizationService.GetCurrent());

        [HttpPut]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> Update(OrganizationDTO dto)
            => HandleResponse(await _organizationService.Update(dto));

        [HttpPut("complete-setup")]
        [Authorize(Roles = RoleNames.OwnerAdmin)]
        public async Task<IActionResult> CompleteSetup()
            => HandleResponse(await _organizationService.CompleteSetup());
    }
}
