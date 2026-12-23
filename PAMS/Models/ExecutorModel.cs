using PAMS.environment;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PAMS.Models
{
    public class ExecutorModel
    {
        public string ID { get; set; }
        public string Name { get; set; }

        public static DataTable GetAllExecutor()
        {
               return DB.LoadData("SELECT * FROM [Executors]");
        }
        public static bool AddExecutor(string name)
        {
            return DB.Execute("INSERT INTO [Executors] (Name) VALUES (@name)", ("@name", name));
        }
        public static bool UpdateExecutor(string id, string name)
        {
            return DB.Execute("UPDATE [Executors] SET Name = @name WHERE id = @id", ("@name", name), ("@id", id));
        }
        public static bool DeleteExecutor(string id)
        {
            return DB.Execute("DELETE FROM [Executors] WHERE id = @id", ("@id", id));
        }
    }
}
