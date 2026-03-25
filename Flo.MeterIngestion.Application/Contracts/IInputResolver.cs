namespace Flo.MeterIngestion.Application.Contracts;

public interface IInputResolver
{
    string[] Resolve(string inputPath);
}
