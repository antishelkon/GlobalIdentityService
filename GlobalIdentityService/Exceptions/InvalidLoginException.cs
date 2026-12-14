namespace GlobalIdentityService.Exceptions
{
    public class InvalidLoginException : Exception
    {
        public InvalidLoginException(Exception? innerException = null)
            : base("Invalid login or password", innerException) { }
    }
}
