using System.Data;

namespace Pharma_Track.Data;

public interface IDbConnectionFactory
{
    IDbConnection Create();
}
