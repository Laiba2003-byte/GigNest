using Microsoft.Data.SqlClient;

namespace WorkHive.Models.Repositories;

public class MarketplaceRepository
{
    private readonly string _connectionString;
    public MarketplaceRepository(IConfiguration configuration) => _connectionString =
        configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("DefaultConnection is missing.");

    public void ToggleSavedJob(int userId, int jobId) => Toggle("SavedJobs", "job_id", userId, jobId);
    public void ToggleSavedFreelancer(int userId, int freelancerId) => Toggle("SavedFreelancers", "freelancer_id", userId, freelancerId);

    public HashSet<int> GetSavedJobIds(int userId) => GetIds("SavedJobs", "job_id", userId);
    public HashSet<int> GetSavedFreelancerIds(int userId) => GetIds("SavedFreelancers", "freelancer_id", userId);

    public List<Job> GetSavedJobs(int userId)
    {
        var ids = GetSavedJobIds(userId);
        return ids.Select(GetJob).Where(j => j is not null).Cast<Job>().ToList();
    }

    public List<Freelancer> GetSavedFreelancers(int userId, FreelancerRepository freelancers) =>
        GetSavedFreelancerIds(userId).Select(freelancers.GetFreelancerById).Where(f => f.FreelancerId > 0).ToList();

    public void AddNotification(int userId, string message, string? link = null)
    {
        using var connection = new SqlConnection(_connectionString); connection.Open();
        using var command = new SqlCommand("INSERT INTO Notifications(user_id,message,link,is_read,created_at) VALUES(@user,@message,@link,0,SYSUTCDATETIME())", connection);
        command.Parameters.AddWithValue("@user", userId); command.Parameters.AddWithValue("@message", message);
        command.Parameters.AddWithValue("@link", link ?? (object)DBNull.Value); command.ExecuteNonQuery();
    }

    public List<Notification> GetNotifications(int userId, int limit = 50)
    {
        var result = new List<Notification>();
        using var connection = new SqlConnection(_connectionString); connection.Open();
        using var command = new SqlCommand("SELECT TOP (@limit) notification_id,user_id,message,link,is_read,created_at FROM Notifications WHERE user_id=@user ORDER BY created_at DESC", connection);
        command.Parameters.AddWithValue("@limit", limit); command.Parameters.AddWithValue("@user", userId);
        using var reader = command.ExecuteReader();
        while (reader.Read()) result.Add(new Notification { NotificationId=(int)reader["notification_id"], UserId=(int)reader["user_id"], Message=(string)reader["message"], Link=reader["link"] as string, IsRead=(bool)reader["is_read"], CreatedAt=(DateTime)reader["created_at"] });
        return result;
    }

    public int GetUnreadCount(int userId)
    {
        using var connection = new SqlConnection(_connectionString); connection.Open();
        using var command = new SqlCommand("SELECT COUNT(*) FROM Notifications WHERE user_id=@user AND is_read=0", connection);
        command.Parameters.AddWithValue("@user", userId); return (int)command.ExecuteScalar()!;
    }

    public void MarkAllRead(int userId)
    {
        using var connection = new SqlConnection(_connectionString); connection.Open();
        using var command = new SqlCommand("UPDATE Notifications SET is_read=1 WHERE user_id=@user", connection);
        command.Parameters.AddWithValue("@user", userId); command.ExecuteNonQuery();
    }

    private void Toggle(string table, string idColumn, int userId, int itemId)
    {
        using var connection = new SqlConnection(_connectionString); connection.Open();
        var sql = $"IF EXISTS(SELECT 1 FROM {table} WHERE user_id=@user AND {idColumn}=@item) DELETE FROM {table} WHERE user_id=@user AND {idColumn}=@item ELSE INSERT INTO {table}(user_id,{idColumn}) VALUES(@user,@item)";
        using var command = new SqlCommand(sql, connection); command.Parameters.AddWithValue("@user", userId); command.Parameters.AddWithValue("@item", itemId); command.ExecuteNonQuery();
    }

    private HashSet<int> GetIds(string table, string idColumn, int userId)
    {
        var ids = new HashSet<int>(); using var connection = new SqlConnection(_connectionString); connection.Open();
        using var command = new SqlCommand($"SELECT {idColumn} FROM {table} WHERE user_id=@user", connection); command.Parameters.AddWithValue("@user", userId);
        using var reader = command.ExecuteReader(); while(reader.Read()) ids.Add((int)reader[idColumn]); return ids;
    }

    private Job? GetJob(int id)
    {
        using var connection = new SqlConnection(_connectionString); connection.Open();
        using var command = new SqlCommand("SELECT job_id,client_id,title,description,budget,status,posted_at FROM Jobs WHERE job_id=@id", connection); command.Parameters.AddWithValue("@id", id);
        using var r=command.ExecuteReader(); return r.Read() ? new Job { job_id=(int)r["job_id"], client_id=(int)r["client_id"], title=(string)r["title"], description=(string)r["description"], budget=r["budget"] as decimal?, status=(string)r["status"], PostedAt=(DateTime)r["posted_at"] } : null;
    }
}
