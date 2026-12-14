namespace GlobalIdentityService.Exceptions
{
    public class OAuthException : Exception
    {
        public string FieldName { get; }

        public OAuthException(string fieldName, string message, Exception? innerException = null)
            : base(message, innerException)
        {
            FieldName = fieldName;
        }
    }
}
