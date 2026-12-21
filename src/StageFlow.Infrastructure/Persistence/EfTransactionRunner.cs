using StageFlow.Application;

namespace StageFlow.Infrastructure.Persistence;

public class EfTransactionRunner(AppDbContext dbContext) : ITransactionRunner
{
    public async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync();

        var result = await action();

        await transaction.CommitAsync();

        return result;
    }
}