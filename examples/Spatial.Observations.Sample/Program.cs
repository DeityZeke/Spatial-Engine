System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
if (args is ["measure", var file]) Measurements.Run(file);
else Check.Run();
