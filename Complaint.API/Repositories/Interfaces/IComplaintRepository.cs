using Complaint.API.Models;

namespace Complaint.API.Repositories.Interfaces;

public interface IComplaintRepository
{
    Task<ComplaintModel?> GetByIdAsync(int id);
    Task<List<ComplaintModel>> GetByUserIdAsync(int userId);
    Task AddAsync(ComplaintModel complaint);
    Task UpdateAsync(ComplaintModel complaint);
}
