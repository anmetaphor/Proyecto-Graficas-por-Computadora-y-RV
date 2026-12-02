public interface IInteractuable
{
    string TextoInteraccion { get; }
    void Interactuar(InteraccionJugador jugador);
}
