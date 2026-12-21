static class Forcing
{
    public static double Buoyancy(double value,double background,double gravity,double reference)
        =>gravity*(value-background)/reference;

    // Prescribed heat flux in W/m² times the finite overlap fraction.
    public static double Patch(double flux,double centre,double pitch,double width)
        =>flux*Max(0,Min(centre+pitch/2,width*.5)-Max(centre-pitch/2,-width*.5))/pitch;
}
