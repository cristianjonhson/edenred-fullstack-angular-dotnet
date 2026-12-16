namespace SupportTickets.Application;

public sealed class NotFoundException(string resource, object key) : Exception($"No se encontró el recurso {resource} '{key}'.");
