namespace MCCVideoCall.API.Services;

public interface IExternalSystemValidator
{
    Task<(bool IsValid, string Message)> ValidateDoctorPatientRelationshipAsync(string doctorId, string patientId);
    Task<string> GetDoctorDisplayNameAsync(string doctorId);
    Task<string> GetPatientDisplayNameAsync(string patientId);
}

public class ExternalSystemValidator : IExternalSystemValidator
{
    private readonly ILogger<ExternalSystemValidator> _logger;

    public ExternalSystemValidator(ILogger<ExternalSystemValidator> logger)
    {
        _logger = logger;
    }

    public async Task<(bool IsValid, string Message)> ValidateDoctorPatientRelationshipAsync(string doctorId, string patientId)
    {
        _logger.LogInformation("Validating relationship: Doctor={DoctorId}, Patient={PatientId}", doctorId, patientId);

        if (string.IsNullOrWhiteSpace(doctorId))
            return (false, "DoctorId is required.");

        if (string.IsNullOrWhiteSpace(patientId))
            return (false, "PatientId is required.");

        await Task.CompletedTask;
        return (true, "Validation passed");
    }

    public async Task<string> GetDoctorDisplayNameAsync(string doctorId)
    {
        await Task.CompletedTask;
        return $"Dr. {doctorId}";
    }

    public async Task<string> GetPatientDisplayNameAsync(string patientId)
    {
        await Task.CompletedTask;
        return $"Patient {patientId}";
    }
}
