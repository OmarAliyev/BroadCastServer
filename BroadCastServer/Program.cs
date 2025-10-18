using System.Net;
using System.Net.Sockets;
using System.Text;

class BroadcastServer
{
    static List<TcpClient> clients = new List<TcpClient>();
    static object locker = new object();

    static void Main()
    {
        TcpListener server = new TcpListener(IPAddress.Any, 5000);
        server.Start();
        Console.WriteLine(" Server başladı... Müşterilər qoşula biler.");

        Thread acceptThread = new Thread(() =>
        {
            while (true)
            {
                TcpClient client = server.AcceptTcpClient();
                lock (locker)
                    clients.Add(client);

                Console.WriteLine("Yeni client qoşuldu.");

                Thread clientThread = new Thread(() => HandleClient(client));
                clientThread.Start();
            }
        });
        acceptThread.Start();

        while (true)
        {
            string msg = Console.ReadLine();
            BroadcastMessage("[SERVER]: " + msg);
        }
    }

    static void HandleClient(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        byte[] buffer = new byte[1024];

        try
        {
            while (true)
            {
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                if (bytesRead == 0)
                    break;

                string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                Console.WriteLine(" " + message);

                BroadcastMessage(message, client);
            }
        }
        catch
        {
            Console.WriteLine("Client ayrıldı.");
        }
        finally
        {
            lock (locker)
                clients.Remove(client);

            client.Close();
        }
    }

    static void BroadcastMessage(string message, TcpClient excludeClient = null)
    {
        byte[] data = Encoding.UTF8.GetBytes(message);

        lock (locker)
        {
            List<TcpClient> disconnected = new List<TcpClient>();

            foreach (var client in clients)
            {
                if (client == excludeClient) continue;

                try
                {
                    NetworkStream stream = client.GetStream();
                    stream.Write(data, 0, data.Length);
                }
                catch
                {
                    disconnected.Add(client);
                }
            }

            foreach (var dc in disconnected)
                clients.Remove(dc);
        }
    }
}
