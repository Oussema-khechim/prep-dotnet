namespace TicketDesk.Api.Exceptions;

// En C#, TOUTES les exceptions sont "unchecked" : pas de "throws" dans les signatures.
public class NotFoundException(string message) : Exception(message);

public class BusinessRuleException(string message) : Exception(message);
