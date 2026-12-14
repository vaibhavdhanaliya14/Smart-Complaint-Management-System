using Complaint.API.Models;

namespace Complaint.API.Services.Interfaces;

public interface IComplaintService
{
    Task<ComplaintModel?> GetById(int id);
    Task<List<ComplaintModel>> GetByUserId(int userId);
}
