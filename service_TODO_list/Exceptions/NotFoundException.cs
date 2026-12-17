namespace service_TODO_list.Exceptions;

public class NotFoundException: AppException
{
    public NotFoundException() 
        : base("Record not found", StatusCodes.Status404NotFound, "Not Found")
    {
    }
}