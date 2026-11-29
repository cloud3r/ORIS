namespace CustomHttpServer.Framework.Attributes;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Method,
    Inherited = true)]
public sealed class AuthorizeAttribute : Attribute
{
}