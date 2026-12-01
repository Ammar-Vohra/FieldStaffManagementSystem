using System.ComponentModel.DataAnnotations;

namespace FieldStaff.Application.Features.RolePermissions.DTOs
{
    public class UpdateRolePermissionStatusRequestDto
    {
        [Required]
        public bool IsActive { get; set; }
    }
}
