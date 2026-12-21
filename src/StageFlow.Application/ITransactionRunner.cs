namespace StageFlow.Application;

public interface ITransactionRunner
{
    Task<T> ExecuteAsync<T>(Func<Task<T>> action);
}