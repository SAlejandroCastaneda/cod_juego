// Datos que sobreviven al cambio de escena (por ejemplo, del día al menú y al día siguiente).
// No es un componente: no se arrastra a ningún objeto, solo debe existir como archivo en Assets.
public static class DatosPartida
{
    public static int dinero = 0;

    // Llámalo desde el menú al empezar una partida nueva
    public static void Reiniciar()
    {
        dinero = 0;
    }
}