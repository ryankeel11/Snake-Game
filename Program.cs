using System.Net;
using System.Net.Sockets;
using System.Text;
using MySql.Data.MySqlClient;
using GUI.Client.Controllers;

namespace WebServer;

class Program
{
    private static string connectionString = "server=atr.eng.utah.edu;uid=u1506192;pwd=RunTimeError1;database=u1506192";
    
    static void Main(string[] args)
    {
        Console.WriteLine("Starting web server on port 11001...");
        
        TcpListener listener = new TcpListener(IPAddress.Any, 11001);
        listener.Start();
        
        Console.WriteLine("Server started! Navigate to http://localhost:11001");
        
        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            Console.WriteLine("Client connected!");
            
            // Handle each client in a separate thread
            _ = Task.Run(() => HandleClient(client));
        }
    }
    
    static void HandleClient(TcpClient client)
{
    try
    {
        using (NetworkStream stream = client.GetStream())
        using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
        using (StreamWriter writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = false })
        {
            // Read the HTTP request line
            string requestLine = reader.ReadLine();
            Console.WriteLine($"Request: {requestLine}");
            
            if (string.IsNullOrEmpty(requestLine))
                return;
            
            // Read and discard headers
            while (true)
            {
                string headerLine = reader.ReadLine();
                if (string.IsNullOrEmpty(headerLine))
                    break;
            }
            
            // Parse the request
            string[] parts = requestLine.Split(' ');
            if (parts.Length < 2)
                return;
            
            string path = parts[1];
            
            // Route to appropriate handler
            string htmlResponse;
            if (path == "/")
            {
                htmlResponse = GetHomePage();
            }
            else if (path == "/games")
            {
                htmlResponse = GetAllGamesPage();
            }
            else if (path.StartsWith("/games?gid="))
            {
                string query = path.Split('?')[1];
                string gid = query.Split('=')[1];
                htmlResponse = GetSpecificGamePage(int.Parse(gid));
            }
            else
            {
                htmlResponse = "<html><h1>404 - Not Found</h1></html>";
            }
            
            // Build complete HTTP response
            StringBuilder response = new StringBuilder();
            response.Append("HTTP/1.1 200 OK\r\n");
            response.Append("Connection: close\r\n");
            response.Append("Content-Type: text/html; charset=UTF-8\r\n");
            response.Append($"Content-Length: {htmlResponse.Length}\r\n");
            response.Append("\r\n");
            response.Append(htmlResponse);
            
            // Write everything at once
            writer.Write(response.ToString());
            writer.Flush();
            
            Console.WriteLine($"Sent response ({htmlResponse.Length} bytes)");
        }
        
        client.Close();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error handling client: {ex.Message}");
        Console.WriteLine(ex.StackTrace);
    }
}
    
    static void SendHttpResponse(NetworkConnection connection, string html)
    {
        // Build HTTP header
        string header = "HTTP/1.1 200 OK\r\n" +
                       "Connection: close\r\n" +
                       "Content-Type: text/html; charset=UTF-8\r\n" +
                       $"Content-Length: {html.Length}\r\n" +
                       "\r\n";
        
        // Send header + html
        connection.Send(header.TrimEnd() + "\n" + html);
    }
    
    static string GetHomePage()
    {
        return "<html><h3>Welcome to the Snake Games Database!</h3><a href=\"/games\">View Games</a></html>";
    }
    
    static string GetAllGamesPage()
    {
        StringBuilder html = new StringBuilder();
        html.Append("<html>");
        html.Append("<table border=\"1\">");
        html.Append("<thead><tr><td>ID</td><td>Start</td><td>End</td></tr></thead>");
        html.Append("<tbody>");
        
        using (MySqlConnection conn = new MySqlConnection(connectionString))
        {
            conn.Open();
            MySqlCommand cmd = new MySqlCommand("SELECT ID, StartTime, EndTime FROM Games", conn);
            MySqlDataReader reader = cmd.ExecuteReader();
            
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                string start = reader.GetDateTime(1).ToString();
                string end = reader.IsDBNull(2) ? "In Progress" : reader.GetDateTime(2).ToString();
                
                html.Append("<tr>");
                html.Append($"<td><a href=\"/games?gid={id}\">{id}</a></td>");
                html.Append($"<td>{start}</td>");
                html.Append($"<td>{end}</td>");
                html.Append("</tr>");
            }
        }
        
        html.Append("</tbody></table></html>");
        return html.ToString();
    }
    
    static string GetSpecificGamePage(int gameId)
    {
        StringBuilder html = new StringBuilder();
        html.Append("<html>");
        html.Append($"<h3>Stats for Game {gameId}</h3>");
        html.Append("<table border=\"1\">");
        html.Append("<thead><tr><td>Player ID</td><td>Player Name</td><td>Max Score</td><td>Enter Time</td><td>Leave Time</td></tr></thead>");
        html.Append("<tbody>");
        
        using (MySqlConnection conn = new MySqlConnection(connectionString))
        {
            conn.Open();
            MySqlCommand cmd = new MySqlCommand(
                "SELECT ID, Name, MaxScore, EnterTime, LeaveTime FROM Players WHERE GameID = @gid",
                conn);
            cmd.Parameters.AddWithValue("@gid", gameId);
            
            MySqlDataReader reader = cmd.ExecuteReader();
            
            while (reader.Read())
            {
                int id = reader.GetInt32(0);
                string name = reader.GetString(1);
                int maxScore = reader.GetInt32(2);
                string enterTime = reader.GetDateTime(3).ToString();
                string leaveTime = reader.IsDBNull(4) ? "Still Playing" : reader.GetDateTime(4).ToString();
                
                html.Append("<tr>");
                html.Append($"<td>{id}</td>");
                html.Append($"<td>{name}</td>");
                html.Append($"<td>{maxScore}</td>");
                html.Append($"<td>{enterTime}</td>");
                html.Append($"<td>{leaveTime}</td>");
                html.Append("</tr>");
            }
        }
        
        html.Append("</tbody></table></html>");
        return html.ToString();
    }
}