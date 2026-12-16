namespace SupportTickets.Domain;

// Límites del dominio compartidos por validación de entrada y persistencia.
public static class TicketConstraints
{
    public const int TitleMinimumLength = 5;
    public const int TitleMaximumLength = 120;
    public const int DescriptionMinimumLength = 10;
    public const int DescriptionMaximumLength = 2000;
    public const int CommentMinimumLength = 2;
    public const int CommentMaximumLength = 1000;
    public const int UserMaximumLength = 256;
}
