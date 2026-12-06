using MediatR;

namespace Reviews.Application.Common.Interfaces;

/// <summary>Команда змінює стан і не повертає даних.</summary>
public interface ICommand : IRequest;

/// <summary>Команда змінює стан і повертає результат (наприклад, Id створеного документа).</summary>
public interface ICommand<out TResponse> : IRequest<TResponse>;

/// <summary>Запит лише читає дані.</summary>
public interface IQuery<out TResponse> : IRequest<TResponse>;
