using System.Data;

namespace ContactManager.Web.Data;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
