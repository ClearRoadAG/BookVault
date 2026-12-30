using BookVault.Domain;

namespace BookVault.Application;

public readonly record struct CompanyContext(Guid CompanyId);
public sealed record CompanyLimit(Guid CompanyId, Guid Id, string Currency, decimal Amount);

public interface ICompanyOperation
{
    Company Current { get; }
    void Update(CompanyProfile profile);
    void AddLimit(CompanyLimit limit);
    CompanyLimit? FindLimit(Guid id);
    void Rollback();
}

public interface ICompanies
{
    Task<Company> CreateAsync(CompanyProfile profile);
    Task<T> ExecuteAsync<T>(CompanyContext context, Func<ICompanyOperation,T> operation,
        CancellationToken cancellation = default);
}

public enum BackupReason { Manual, BeforeMigration, BeforeUpgrade, BeforeRestore }
public record DatabaseHealth(string Installation, string Schema, int Companies);
public record BackupInfo(DatabaseHealth Health, BackupReason Reason, DateTime Utc, string Sha256);
public interface IDatabase
{
    Task<DatabaseHealth> InitializeAsync();
    Task<DatabaseHealth> CheckAsync();
    Task<string> BackupAsync(BackupReason reason = BackupReason.Manual);
    Task<BackupInfo> VerifyAsync(string file);
    Task<DatabaseHealth> RecoverFreshAsync(string file, string expectedSha256);
    Task<DatabaseHealth> RestoreAsync(string file, string expectedSha256);
}

public sealed class StorageException(string message, Exception? inner = null) : Exception(message, inner);
