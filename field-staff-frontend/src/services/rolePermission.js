import api from "./api"

const assignRolePermission = async (roleId, permissionIds) => {
    const response = await api.post(`/RolePermission/${roleId}/assign`, 
        {
            permissionIds
        }
    );
    return response.data;
};


const getRolePermission = async (roleId) => {
    const response = await api.get(`/RolePermission/${roleId}`);
    return response.data;
};

const deleteRolePermission = async (roleId, permissionId) => {
    const response = await api.delete(`/RolePermission/${roleId}/${permissionId}`);
    return response.data;
};

const restoreRolePermission = async (rolePermissionId) => {
    const response = await api.put(`/RolePermission/${rolePermissionId}`);
    return response.data;
};

const rolePermissionService = {
    assignRolePermission,
    getRolePermission,
    deleteRolePermission,
    restoreRolePermission
};


export default rolePermissionService;