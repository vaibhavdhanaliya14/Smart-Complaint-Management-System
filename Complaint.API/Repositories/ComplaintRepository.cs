using Complaint.API.Data;
using Complaint.API.Models;
using Complaint.API.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Complaint.API.Repositories;

public class ComplaintRepository : IComplaintRepository
{
    private readonly ApplicationDbContext _context;

    public ComplaintRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<ComplaintModel?> GetByIdAsync(int id)
    {
        return await _context.Complaints
            .Include(c => c.AdminUnit)
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<List<ComplaintModel>> GetByUserIdAsync(int userId)
    {
        return await _context.Complaints
            .Include(c => c.AdminUnit)
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(ComplaintModel complaint)
    {
        _context.Complaints.Add(complaint);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(ComplaintModel complaint)
    {
        _context.Complaints.Update(complaint);
        await _context.SaveChangesAsync();
    }
}
