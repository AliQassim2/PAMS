using PAMS.environment;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PAMS.Models
{
    public class ProjectModel
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string StartDate { get; set; }
        public string AllocatedAmount { get; set; }
        public string BeneficiaryID { get; set; }
        public string UserID { get; set; }
        public string CreatedAt { get; set; }
        public string BeneficiaryName { get; set; }
        public string UsernameAdded { get; set; }
        public string WhoAdded { get; set; }

        public ProjectModel(string id = "", string name = "", string type = "", string startDate = "", string allocatedAmount = "", string beneficiaryID = "", string userID = "", string createdAt = "")
        {
            Id = id;
            Name = name;
            Type = type;
            StartDate = startDate;
            AllocatedAmount = allocatedAmount;
            BeneficiaryID = beneficiaryID;
            UserID = userID;
            CreatedAt = createdAt;
        }

        public ProjectModel(string ProjectID)
        {
            DataTable? data = DB.LoadData("select * from infoProjects where ID = @id", ("@id", ProjectID));
            if (data == null || data.Rows.Count == 0)
            {
                throw new Exception("Project not found");
            }
            Id = data.Rows[0]["ID"].ToString();
            Name = data.Rows[0]["Name"].ToString();
            Type = data.Rows[0]["Type"].ToString();
            StartDate = data.Rows[0]["StartDate"].ToString();
            AllocatedAmount = data.Rows[0]["AllocatedAmount"].ToString();
            BeneficiaryID = data.Rows[0]["BeneficiaryID"].ToString();
            UserID = data.Rows[0]["add_by"].ToString();
            CreatedAt = data.Rows[0]["CreatedAt"].ToString();
            BeneficiaryName = data.Rows[0]["BeneficiarieName"].ToString();
            UsernameAdded = data.Rows[0]["UsernameAdded"].ToString();
        }
        public static DataTable GetAllProjects()
        {
            return DB.ToLocalTime(DB.LoadData("SELECT * FROM infoProjects"), "CreatedAt")!;
        }
        public static bool AddProject(ProjectModel project)
        {
            return DB.Execute("EXEC AddProject @name, @type, @date, @amount, @benid, @userId",
                ("@name", project.Name), ("@type", byte.Parse(project.Type)), ("@date", SqlValues.Date(project.StartDate)),
                ("@amount", SqlValues.Money(project.AllocatedAmount)), ("@benid", SqlValues.Id(project.BeneficiaryID)), ("@userId", SqlValues.Id(project.UserID)));
        }
        public static bool UpdateProject(ProjectModel project)
        {
            // Named arguments match the stored procedure's parameter names.
            return DB.Execute("EXEC UpdateProject @name = @name, @type = @type, @date = @date, @amount = @amount, @benid = @benid, @Id = @Id",
                ("@name", project.Name), ("@type", byte.Parse(project.Type)), ("@date", SqlValues.Date(project.StartDate)),
                ("@amount", SqlValues.Money(project.AllocatedAmount)), ("@benid", SqlValues.Id(project.BeneficiaryID)), ("@Id", SqlValues.Id(project.Id)));
        }
        public static bool DeleteProject(string projectId)
        {
            return DB.Execute("EXEC DeleteProject @Id = @Id", ("@Id", SqlValues.Id(projectId)));

        }
    }
}
