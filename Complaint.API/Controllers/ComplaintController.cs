using System.Security.Claims;
using Complaint.API.DTOs;
using Complaint.API.Models;
using Complaint.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Complaint.API.Controllers;

// Phase 2: read endpoints only. Officer access by unit scope is added in Phase 4.
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ComplaintController : ControllerBase
{
    private readonly IComplaintService _service;

    public ComplaintController(IComplaintService service)
    {
        _service = service;
    }

    [HttpGet("mine")]
    [Authorize(Roles = nameof(UserRole.Citizen))]
    public async Task<IActionResult> GetMine()
    {
        var complaints = await _service.GetByUserId(GetCurrentUserId());
        return Ok(complaints.Select(MapToDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var complaint = await _service.GetById(id);
        if (complaint == null)
        {
            return NotFound(new { message = $"Complaint with ID {id} not found." });
        }

        var userId = GetCurrentUserId();
        if (complaint.UserId != userId && complaint.AssignedWorkerId != userId)
        {
            return Forbid();
        }

        return Ok(MapToDto(complaint));
    }

    private int GetCurrentUserId()
    {
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(idClaim, out var id))
        {
            return id;
        }
        throw new UnauthorizedAccessException("User identifier claim is missing or invalid.");
    }

    private static ComplaintResponseDto MapToDto(ComplaintModel c) => new()
    {
        Id = c.Id,
        Category = c.Category.ToString(),
        Status = c.Status.ToString(),
        Latitude = c.Latitude,
        Longitude = c.Longitude,
        Landmark = c.Landmark,
        BeforePhotoPath = c.BeforePhotoPath,
        AfterPhotoPath = c.AfterPhotoPath,
        AdminUnitId = c.AdminUnitId,
        AdminUnitName = c.AdminUnit?.Name,
        AdminUnitNameHi = c.AdminUnit?.NameHi,
        IsRoutingApproximate = c.IsRoutingApproximate,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
        DueAt = c.DueAt,
        ResolvedAt = c.ResolvedAt,
        EscalationLevel = c.EscalationLevel,
        CitizenRating = c.CitizenRating,
        ReopenCount = c.ReopenCount,
        RejectionReason = c.RejectionReason
    };
}
