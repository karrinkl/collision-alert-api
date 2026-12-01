namespace CollisionAlert.Api;

/// <summary>Группы ролей для авторизации.</summary>
public static class Roles
{
    public const string Operator = "operator";
    public const string ShiftLead = "shift_lead";
    public const string Admin = "admin";
    public const string Service = "service";

    /// <summary>Роли сотрудников, работающих с тревогами.</summary>
    public const string Staff = $"{Operator},{ShiftLead},{Admin}";
}
