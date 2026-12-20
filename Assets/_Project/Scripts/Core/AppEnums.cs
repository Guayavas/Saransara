namespace HablaConmigo.Core
{
    public enum StarLevel
    {
        OneStar = 1,
        TwoStars = 2,
        ThreeStars = 3
    }

    public enum WordCategory
    {
        Familia,
        Objetos,
        Animales,
        Comida,
        Acciones,
        Emociones
    }

    public enum SensoryMode
    {
        Dinamico,
        Equilibrado,
        CalmaTotal
    }

    public enum GraphicQualityTier
    {
        Bajo,
        Medio,
        Alto
    }

    public enum ActivityModuleId
    {
        TarjetasVivas,
        CajaMagica,
        ArmaLaAccion,
        Cuentos,
        // Phase-2 pluggable module slots (not implemented in v1.0).
        Escritura,
        Matematicas
    }
}
