using Complaint.API.Models;
using Complaint.API.Repositories.Interfaces;
using Complaint.API.Services.Interfaces;

namespace Complaint.API.Services;

// Phase 2 keeps only the read side. Create, assign, resolve and the rest arrive in Phase 4.
public class ComplaintService : IComplaintService
{
    private readonly IComplaintRepository _repo;

    public ComplaintService(IComplaintRepository repo)
    {
        _repo = repo;
    }

    public Task<ComplaintModel?> GetById(int id) => _repo.GetByIdAsync(id);

    public Task<List<ComplaintModel>> GetByUserId(int userId) => _repo.GetByUserIdAsync(userId);
}
