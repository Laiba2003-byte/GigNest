using Microsoft.Data.SqlClient;

namespace WorkHive.Models.Repositories;

public class AdminRepository
{
    private readonly string _cs; public AdminRepository(IConfiguration c)=>_cs=c.GetConnectionString("DefaultConnection")??throw new InvalidOperationException();
    public Dictionary<string,int> GetMetrics(){using var c=new SqlConnection(_cs);c.Open();var result=new Dictionary<string,int>();foreach(var (name,sql) in new[]{("Users","SELECT COUNT(*) FROM Users"),("Jobs","SELECT COUNT(*) FROM Jobs"),("OpenJobs","SELECT COUNT(*) FROM Jobs WHERE status='Open'"),("Contracts","SELECT COUNT(*) FROM Contracts"),("CompletedContracts","SELECT COUNT(*) FROM Contracts WHERE status='Completed'"),("OpenReports","SELECT COUNT(*) FROM Reports WHERE status='Open'")}){using var q=new SqlCommand(sql,c);result[name]=(int)q.ExecuteScalar()!;}return result;}
    public List<Report> GetReports(){var x=new List<Report>();using var c=new SqlConnection(_cs);c.Open();using var q=new SqlCommand("SELECT * FROM Reports ORDER BY CASE status WHEN 'Open' THEN 0 ELSE 1 END,created_at DESC",c);using var r=q.ExecuteReader();while(r.Read())x.Add(new Report{ReportId=(int)r["report_id"],ReporterId=(int)r["reporter_id"],ReportedUserId=r["reported_user_id"] as int?,JobId=r["job_id"] as int?,Reason=(string)r["reason"],Status=(string)r["status"],CreatedAt=(DateTime)r["created_at"]});return x;}
    public void CreateReport(Report report){using var c=new SqlConnection(_cs);c.Open();using var q=new SqlCommand("INSERT INTO Reports(reporter_id,reported_user_id,job_id,reason,status,created_at) VALUES(@r,@u,@j,@reason,'Open',SYSUTCDATETIME())",c);q.Parameters.AddWithValue("@r",report.ReporterId);q.Parameters.AddWithValue("@u",report.ReportedUserId??(object)DBNull.Value);q.Parameters.AddWithValue("@j",report.JobId??(object)DBNull.Value);q.Parameters.AddWithValue("@reason",report.Reason);q.ExecuteNonQuery();}
    public void UpdateReport(int id,string status){using var c=new SqlConnection(_cs);c.Open();using var q=new SqlCommand("UPDATE Reports SET status=@s WHERE report_id=@id",c);q.Parameters.AddWithValue("@s",status);q.Parameters.AddWithValue("@id",id);q.ExecuteNonQuery();}
}
