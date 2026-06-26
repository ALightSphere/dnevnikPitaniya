namespace DietDiary;

public sealed class Product
{
    public string Name { get; set; } = "";
    public double Cal { get; set; }
    public double Prot { get; set; }
    public double Fat { get; set; }
    public double Carb { get; set; }
    public double? Portion { get; set; }
    public double? MaxPortion { get; set; }
    public Dictionary<string, double>? Micros { get; set; }
}

public sealed class Entry
{
    public string Name { get; set; } = "";
    public string Meal { get; set; } = "breakfast"; 
    public double Grams { get; set; }
    public double Cal { get; set; }
    public double Prot { get; set; }
    public double Fat { get; set; }
    public double Carb { get; set; }
    public Dictionary<string, double>? Micros { get; set; }
}

public sealed class Diet
{
    public object Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public string Breakfast { get; set; } = "";
    public string Lunch { get; set; } = "";
    public string Dinner { get; set; } = "";
}

public sealed class WaterDay
{
    public int Filled { get; set; }
    public int Total { get; set; }
}

public sealed class UserProfile
{
    public string Sex { get; set; } = "m"; 
    public int Age { get; set; }
    public double Weight { get; set; }
    public double Height { get; set; }
    public string Activity { get; set; } = "moderate"; 
}

public sealed class SupportTicket
{
    public string? Id { get; set; }
    public string Username { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Message { get; set; } = "";
    public string? CreatedAt { get; set; }
}
