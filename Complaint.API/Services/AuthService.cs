using System.Security.Cryptography;
using Complaint.API.Auth;
using Complaint.API.Data;
using Complaint.API.DTOs;
using Complaint.API.Models;
using Complaint.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Complaint.API.Services;

public class AuthService : IAuthService
{
    private static readonly PasswordHasher<OtpCode> OtpHasher = new();
    private static readonly PasswordHasher<User> UserHasher = new();

    // Used to spend the same time on an unknown mobile as on a wrong password.
    private static readonly string DummyPasswordHash = UserHasher.HashPassword(new User(), "dummy-password-for-timing");

    private readonly ApplicationDbContext _db;
    private readonly IJwtService _jwt;
    private readonly IOtpSender _sender;
    private readonly OtpOptions _otp;
    private readonly TimeProvider _time;

    public AuthService(
        ApplicationDbContext db,
        IJwtService jwt,
        IOtpSender sender,
        IOptions<OtpOptions> otpOptions,
        TimeProvider time)
    {
        _db = db;
        _jwt = jwt;
        _sender = sender;
        _otp = otpOptions.Value;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task<OtpRequestResult> RequestOtpAsync(string mobile, CancellationToken cancellationToken = default)
    {
        if (!MobileNumber.IsValid(mobile))
        {
            return new(OtpRequestStatus.InvalidMobile);
        }

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Mobile == mobile, cancellationToken);
        if (user is { Role: not UserRole.Citizen })
        {
            return new(OtpRequestStatus.StaffAccount);
        }
        if (user is { IsActive: false })
        {
            return new(OtpRequestStatus.AccountDisabled);
        }

        var now = Now;
        var windowStart = now.AddMinutes(-_otp.RequestWindowMinutes);

        var recent = await _db.OtpCodes
            .Where(o => o.Mobile == mobile && o.CreatedAt > windowStart)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

        if (recent.Count > 0)
        {
            var sinceLast = now - recent[0].CreatedAt;
            var cooldown = TimeSpan.FromSeconds(_otp.ResendCooldownSeconds);
            if (sinceLast < cooldown)
            {
                return new(OtpRequestStatus.TooSoon, RetryAfterSeconds: CeilSeconds(cooldown - sinceLast));
            }
        }

        if (recent.Count >= _otp.MaxRequestsPerWindow)
        {
            var oldestInWindow = recent[^1].CreatedAt;
            var retryAfter = oldestInWindow.AddMinutes(_otp.RequestWindowMinutes) - now;
            return new(OtpRequestStatus.TooManyRequests, RetryAfterSeconds: CeilSeconds(retryAfter));
        }

        // A new code cancels any earlier one, and codes older than the window are no longer needed.
        foreach (var old in recent.Where(o => o.ConsumedAt is null))
        {
            old.ConsumedAt = now;
        }
        await _db.OtpCodes
            .Where(o => o.Mobile == mobile && o.CreatedAt <= windowStart)
            .ExecuteDeleteAsync(cancellationToken);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var otp = new OtpCode
        {
            Mobile = mobile,
            CreatedAt = now,
            ExpiresAt = now.AddMinutes(_otp.ExpiryMinutes)
        };
        otp.CodeHash = OtpHasher.HashPassword(otp, code);
        _db.OtpCodes.Add(otp);
        await _db.SaveChangesAsync(cancellationToken);

        try
        {
            await _sender.SendAsync(mobile, code, cancellationToken);
        }
        catch (OtpDeliveryUnavailableException)
        {
            _db.OtpCodes.Remove(otp);
            await _db.SaveChangesAsync(cancellationToken);
            return new(OtpRequestStatus.DeliveryUnavailable);
        }

        return new(OtpRequestStatus.Sent, ExpiresInSeconds: _otp.ExpiryMinutes * 60);
    }

    public async Task<OtpVerifyResult> VerifyOtpAsync(string mobile, string code, string? name, CancellationToken cancellationToken = default)
    {
        if (!MobileNumber.IsValid(mobile))
        {
            return new(OtpVerifyStatus.InvalidMobile);
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Mobile == mobile, cancellationToken);
        if (user is { Role: not UserRole.Citizen })
        {
            return new(OtpVerifyStatus.StaffAccount);
        }
        if (user is { IsActive: false })
        {
            return new(OtpVerifyStatus.AccountDisabled);
        }

        var otp = await _db.OtpCodes
            .Where(o => o.Mobile == mobile && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (otp is null)
        {
            return new(OtpVerifyStatus.NoActiveCode);
        }

        var now = Now;
        if (now >= otp.ExpiresAt)
        {
            return new(OtpVerifyStatus.Expired);
        }
        if (otp.Attempts >= _otp.MaxAttempts)
        {
            return new(OtpVerifyStatus.TooManyAttempts);
        }

        if (OtpHasher.VerifyHashedPassword(otp, otp.CodeHash, code ?? string.Empty) == PasswordVerificationResult.Failed)
        {
            otp.Attempts++;
            await _db.SaveChangesAsync(cancellationToken);
            var left = _otp.MaxAttempts - otp.Attempts;
            return left > 0
                ? new(OtpVerifyStatus.InvalidCode, AttemptsLeft: left)
                : new(OtpVerifyStatus.TooManyAttempts);
        }

        otp.ConsumedAt = now;

        var trimmedName = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        var isNewUser = user is null;
        if (user is null)
        {
            user = new User
            {
                Mobile = mobile,
                Name = trimmedName ?? string.Empty,
                Role = UserRole.Citizen,
                CreatedAt = now
            };
            _db.Users.Add(user);
        }
        else if (trimmedName is not null && string.IsNullOrEmpty(user.Name))
        {
            user.Name = trimmedName;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return new(OtpVerifyStatus.Success, ToResponse(user, isNewUser));
    }

    public async Task<AuthResponseDto?> StaffLoginAsync(string mobile, string password, CancellationToken cancellationToken = default)
    {
        var user = MobileNumber.IsValid(mobile)
            ? await _db.Users.FirstOrDefaultAsync(u => u.Mobile == mobile, cancellationToken)
            : null;

        if (user is null || user.Role == UserRole.Citizen || !user.IsActive || user.PasswordHash is null)
        {
            UserHasher.VerifyHashedPassword(new User(), DummyPasswordHash, password ?? string.Empty);
            return null;
        }

        var result = UserHasher.VerifyHashedPassword(user, user.PasswordHash, password ?? string.Empty);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = UserHasher.HashPassword(user, password!);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return ToResponse(user, isNewUser: false);
    }

    private AuthResponseDto ToResponse(User user, bool isNewUser)
    {
        var token = _jwt.GenerateToken(user);
        return new AuthResponseDto
        {
            Token = token.Token,
            ExpiresAt = token.ExpiresAt,
            UserId = user.Id,
            Name = user.Name,
            Role = user.Role.ToString(),
            AdminUnitId = user.AdminUnitId,
            PreferredLanguage = user.PreferredLanguage,
            IsNewUser = isNewUser
        };
    }

    private static int CeilSeconds(TimeSpan span) => Math.Max(1, (int)Math.Ceiling(span.TotalSeconds));
}
