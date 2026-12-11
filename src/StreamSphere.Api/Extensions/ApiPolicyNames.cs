namespace StreamSphere.Api.Extensions;

// Имена политик CORS в Api. Вынесены в константы, чтобы не рассеивать
// строковые литералы между AddCors и UseCors.
public static class ApiPolicyNames
{
    public const string Frontend = "Frontend";
}
