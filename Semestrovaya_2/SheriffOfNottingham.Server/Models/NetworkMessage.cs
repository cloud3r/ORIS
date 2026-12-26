namespace SheriffOfNottingham.Server.Models;

public class NetworkMessage<T>
{
    public MessageType Type { get; set; }
    public T? Data { get; set; }
}