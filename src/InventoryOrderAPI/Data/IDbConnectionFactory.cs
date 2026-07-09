using System.Data;

namespace InventoryOrderAPI.Data;

// Abstracting connection creation behind an interface keeps repositories
// testable (mockable) and keeps the connection string/config concern
// out of the repository layer entirely.
public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
