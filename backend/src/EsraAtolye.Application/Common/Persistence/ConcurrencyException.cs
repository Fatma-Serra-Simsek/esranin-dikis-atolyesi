namespace EsraAtolye.Application.Common.Persistence;

public sealed class ConcurrencyException(string message, Exception? innerException = null)
    : Exception(message, innerException);
