using GlobalIdentityService.Dto;
using GlobalIdentityService.Exceptions;
using OpenIddict.Abstractions;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace GlobalIdentityService
{
    public static class FieldValidation
    {
        public static void ValidateNotNullOrEmpty(this string? value, [CallerArgumentExpression(nameof(value))] string? fieldName = null)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                var name = fieldName ?? "value";
                throw new ValidationException(name, $"{name} is requred");
            }
        }
        public static void ValidateNoWhiteSpaces(this string? value, [CallerArgumentExpression(nameof(value))] string? fieldName = null)
        {
            if (!string.IsNullOrEmpty(value) && value.Any(char.IsWhiteSpace))
            {
                var name = fieldName ?? "value";
                throw new ValidationException(name, $"{name} must not contain spaces");
            }
        }

        public static void ValidateEmail(string? value, string fieldName)
        {
            ValidateNotNullOrEmpty(value, fieldName);
            ValidateNoWhiteSpaces(value, fieldName);

            if (!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(value))
            {
                throw new ValidationException(fieldName, "Invalid email format");
            }
        }
        public static void ValidateLength(this string value, int min, int max, [CallerArgumentExpression(nameof(value))] string? fieldName = null)
        {
            if (value.Length < min || value.Length > max)
            {
                var name = fieldName ?? "value";
                throw new ValidationException(name, $"{name} length must be between {min} and {max}");
            }
        }
        public static void ValidateLengthIfNotNull(this string? value, int min, int max, [CallerArgumentExpression(nameof(value))] string? fieldName = null)
        {
            if (value is null)
                return;
            ValidateLength(value, min, max, fieldName);
        }
        public static void ValidateNotEmpty(this string? value, [CallerArgumentExpression(nameof(value))] string? fieldName = null)
        {
            if (value is not null && string.IsNullOrWhiteSpace(value))
            {
                var name = fieldName ?? "value";
                throw new ValidationException(name, $"{name} must not be null");
            }
        }
        public static void ValidateNotNullEnglishSymbols(this string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !Regex.IsMatch(value, @"\A[a-zA-Z0-9][a-zA-Z0-9._-]*\z"))
                throw new ValidationException("clientId", "Use 1-100 ASCII letters, digits, dots, underscores or hyphens. Start with a letter or digit.");
        }
        public static void ValidateLoginMode(this OpenIddictRequest request)
        {
            if (request.MaxAge is not null || request.GetPromptValues().Any(p => p != PromptValues.None))
            {
                throw new OAuthException(Errors.InvalidRequest, "Unsupported login mode.");
            }
        }
    }
}
