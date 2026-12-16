using UnityEngine;

public interface IInteractuar
{
    void Interactuar();
}

public interface ITextoInteraccion
{
    string TextoInteraccion { get; }
}

public interface IRangoInteraccion
{
    float DistanciaMaximaInteraccion { get; }
}