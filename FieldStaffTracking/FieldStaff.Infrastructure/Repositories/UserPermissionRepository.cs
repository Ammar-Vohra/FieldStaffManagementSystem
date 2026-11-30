
using FieldStaff.Application.Features.UserPermissions.Interfaces;
using FieldStaff.Domain.Entities;
using FieldStaff.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldStaff.Infrastructure.Repositories
{
    public class UserPermissionRepository : IUserPermissionRepository
    {
        private readonly FieldStaffDbContext _context;

        public UserPermissionRepository(FieldStaffDbContext context)
        {
            _context = context;
        }

        public async Task<UserPermission> CreateAsync(
            UserPermission userPermission)
        {
            await _context.UserPermissions.AddAsync(userPermission);
            return userPermission;
        }

        public async Task<List<UserPermission>> GetByUserIdAsync(int userId)
        {
            return await _context.UserPermissions
                .Include(up => up.User)
                .Include(up => up.Permission)
                .Where(up =>
                    up.UserId == userId &&
                    !up.IsDeleted &&
                    up.IsActive &&
                    up.Permission.IsActive &&
                    !up.Permission.IsDeleted)
                .OrderBy(up => up.Permission.PermissionName)
                .ToListAsync();
        }

        public async Task<List<UserPermission>> GetByUserIdIncludingDeletedAsync(
            int userId)
        {
            return await _context.UserPermissions
                .IgnoreQueryFilters()
                .Include(up => up.User)
                .Include(up => up.Permission)
                .Where(up => up.UserId == userId)
                .OrderBy(up => up.Permission.PermissionName)
                .ToListAsync();
        }

        public async Task<UserPermission?> GetByIdAsync(
            int userPermissionId)
        {
            return await _context.UserPermissions
                .Include(up => up.User)
                .Include(up => up.Permission)
                .FirstOrDefaultAsync(up =>
                    up.UserPermissionId == userPermissionId &&
                    !up.IsDeleted);
        }

        public async Task<List<UserPermission>> GetAllAsync()
        {
            return await _context.UserPermissions
                .Include(up => up.User)
                .Include(up => up.Permission)
                .Where(up => !up.IsDeleted)
                .OrderByDescending(up => up.UserPermissionId)
                .ToListAsync();
        }

        public async Task<UserPermission> UpdateAsync(
            UserPermission userPermission)
        {
            _context.UserPermissions.Update(userPermission);
            return userPermission;
        }

        public async Task<bool> ExistsAsync(
            int userId,
            int permissionId,
            int? excludedUserPermissionId = null)
        {
            return await _context.UserPermissions
                .AnyAsync(up =>
                    up.UserId == userId &&
                    up.PermissionId == permissionId &&
                    !up.IsDeleted &&
                    (!excludedUserPermissionId.HasValue ||
                     up.UserPermissionId != excludedUserPermissionId.Value));
        }

        public async Task<bool> UserExistsAsync(int userId)
        {
            return await _context.Users
                .AnyAsync(u =>
                    u.UserId == userId &&
                    !u.IsDeleted);
        }

        public async Task<bool> PermissionExistsAsync(int permissionId)
        {
            return await _context.Permissions.AnyAsync(p =>
                p.PermissionId == permissionId &&
                !p.IsDeleted &&
                p.IsActive);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
