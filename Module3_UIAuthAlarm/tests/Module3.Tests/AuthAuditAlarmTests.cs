using Common.Alarm;
using Common.Auth;
using Common.Log;

namespace Module3.Tests;

public sealed class AuthAuditAlarmTests
{
    private readonly IPasswordHasher _hasher = new BCryptPasswordHasher();

    [Fact(DisplayName = "PermissionIsolationUnauthorizedTest")]
    public async Task PermissionIsolationUnauthorizedTest()
    {
        var users = SeedUsers.Create(_hasher);
        var auth = new AuthService(new InMemoryUserRepository(users), _hasher);
        var auditRepository = new InMemoryAuditLogRepository();
        var permission = new PermissionService(new AuditService(auditRepository));

        var operatorUser = (await auth.LoginAsync(SeedUsers.OperatorAccount, "Operator@123")).User!;
        var technician = (await auth.LoginAsync(SeedUsers.TechnicianAccount, "Technician@123")).User!;
        var admin = (await auth.LoginAsync(SeedUsers.AdministratorAccount, "Admin@123")).User!;

        Assert.True(permission.HasPermission(operatorUser, Module3Permission.ViewCamera));
        Assert.False(permission.HasPermission(operatorUser, Module3Permission.EditVisionRecipe));
        Assert.False(permission.HasPermission(operatorUser, Module3Permission.EditPlcConfig));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => permission.EnsurePermissionAsync(operatorUser, Module3Permission.EditPlcConfig));

        Assert.True(permission.HasPermission(technician, Module3Permission.EditCameraParameter));
        Assert.True(permission.HasPermission(technician, Module3Permission.ResetFault));
        Assert.False(permission.HasPermission(technician, Module3Permission.EditPlcConfig));
        Assert.False(permission.HasPermission(technician, Module3Permission.BackupDatabase));

        foreach (var item in Enum.GetValues<Module3Permission>())
        {
            Assert.True(permission.HasPermission(admin, item));
        }

        Assert.DoesNotContain(users, x => x.PasswordHash.Contains("@123", StringComparison.OrdinalIgnoreCase));
        Assert.All(users, x => Assert.StartsWith("$2", x.PasswordHash));
    }

    [Fact(DisplayName = "AuditLogIntegrityTest")]
    public async Task AuditLogIntegrityTest()
    {
        var repository = new InMemoryAuditLogRepository();
        var audit = new AuditService(repository, () => "192.168.1.66");

        await audit.RecordParameterChangeAsync("guchengyu", "顾承宇", "PARAM_CHANGE", "ST01", "Exposure", "8000", "9000");
        await audit.RecordParameterChangeAsync("chengjinghong", "程景鸿", "PARAM_CHANGE", "ST02", "Threshold", "0.55", "0.62");

        var logs = await repository.QueryAsync();
        Assert.Equal(2, logs.Count);
        Assert.All(logs, item =>
        {
            Assert.False(string.IsNullOrWhiteSpace(item.OperatorAccount));
            Assert.False(string.IsNullOrWhiteSpace(item.OperatorName));
            Assert.False(string.IsNullOrWhiteSpace(item.OperationCode));
            Assert.False(string.IsNullOrWhiteSpace(item.OriginalValue));
            Assert.False(string.IsNullOrWhiteSpace(item.NewValue));
            Assert.Equal("192.168.1.66", item.ClientIp);
            Assert.True(item.OccurredAt <= DateTimeOffset.Now);
        });
    }

    [Fact(DisplayName = "AlarmTriggerFullFlowTest")]
    public async Task AlarmTriggerFullFlowTest()
    {
        var auditRepository = new InMemoryAuditLogRepository();
        var audit = new AuditService(auditRepository);
        var alarmRepository = new InMemoryAlarmRepository();
        var notifier = new InMemoryAlarmNotifier();
        var alarmService = new AlarmService(alarmRepository, notifier, audit);
        var simulation = new FaultSimulationService(alarmService);

        var plc = await simulation.TriggerAsync(FaultSimulationScene.PlcDisconnected, "ST01", "guchengyu");
        var camera = await simulation.TriggerAsync(FaultSimulationScene.CameraOffline, "ST02", "guchengyu");
        var stop = await simulation.TriggerAsync(FaultSimulationScene.EmergencyStop, "ST03", "chengjinghong");

        Assert.Equal(3, alarmRepository.Items.Count);
        Assert.Equal(3, notifier.Items.Count);
        Assert.Contains(alarmService.ActiveAlarms, x => x.AlarmCode == plc.AlarmCode);
        Assert.Contains(alarmService.ActiveAlarms, x => x.AlarmCode == camera.AlarmCode);
        Assert.Equal(AlarmSeverity.EmergencyStop, stop.Severity);

        Assert.True(await alarmService.ResetAsync(camera.AlarmCode, "guchengyu"));
        var history = await alarmRepository.QueryAsync(new AlarmQuery(null, null, "ST02", AlarmSeverity.DeviceFault, "CAMERA_OFFLINE"));
        Assert.Single(history);
        Assert.Equal(AlarmState.Recovered, history[0].State);
        Assert.NotNull(history[0].RecoveredAt);
        Assert.True((await auditRepository.QueryAsync()).Count >= 4);
    }
}
