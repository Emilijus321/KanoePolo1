using UnityEngine;

[System.Serializable]
public class Country
{
    public string code;
    public string name;
    public int rating;
    public Color vest;

    public Country(string code, string name, int rating, Color vest)
    {
        this.code = code;
        this.name = name;
        this.rating = rating;
        this.vest = vest;
    }
}

public static class Countries
{
    public static readonly Country[] All =
    {
        new Country("GER", "Germany", 95, new Color(0.12f, 0.12f, 0.12f)),
        new Country("FRA", "France", 93, new Color(0.15f, 0.3f, 0.8f)),
        new Country("NED", "Netherlands", 90, new Color(1f, 0.5f, 0.05f)),
        new Country("ITA", "Italy", 89, new Color(0.2f, 0.55f, 0.95f)),
        new Country("ESP", "Spain", 86, new Color(0.8f, 0.1f, 0.1f)),
        new Country("GBR", "Great Britain", 85, new Color(0.1f, 0.15f, 0.45f)),
        new Country("DEN", "Denmark", 83, new Color(0.85f, 0.1f, 0.15f)),
        new Country("AUS", "Australia", 80, new Color(1f, 0.8f, 0.1f)),
        new Country("NZL", "New Zealand", 79, new Color(0.08f, 0.08f, 0.08f)),
        new Country("POL", "Poland", 76, new Color(0.95f, 0.95f, 0.95f)),
        new Country("BEL", "Belgium", 74, new Color(0.75f, 0.1f, 0.1f)),
        new Country("IRL", "Ireland", 70, new Color(0.1f, 0.6f, 0.3f)),
        new Country("IRI", "Iran", 68, new Color(0.1f, 0.55f, 0.25f)),
        new Country("JPN", "Japan", 66, new Color(0.1f, 0.2f, 0.6f)),
        new Country("TPE", "Chinese Taipei", 64, new Color(0.15f, 0.3f, 0.7f)),
        new Country("CHN", "China", 62, new Color(0.85f, 0.1f, 0.1f)),
        new Country("CAN", "Canada", 58, new Color(0.85f, 0.1f, 0.1f)),
        new Country("USA", "USA", 56, new Color(0.1f, 0.2f, 0.5f)),
        new Country("ARG", "Argentina", 55, new Color(0.45f, 0.75f, 0.95f)),
        new Country("CZE", "Czechia", 54, new Color(0.2f, 0.3f, 0.7f)),
        new Country("SUI", "Switzerland", 52, new Color(0.85f, 0.1f, 0.1f)),
        new Country("RSA", "South Africa", 50, new Color(0f, 0.45f, 0.25f)),
        new Country("BRA", "Brazil", 49, new Color(1f, 0.85f, 0.1f)),
        new Country("LTU", "Lithuania", 45, new Color(0.98f, 0.75f, 0.1f))
    };

    public static Country Get(string code)
    {
        foreach (Country c in All) if (c.code == code) return c;
        return null;
    }

    public static string Name(string code)
    {
        Country c = Get(code);
        return c != null ? c.name : code;
    }

    public static int Rating(string code)
    {
        Country c = Get(code);
        return c != null ? c.rating : 50;
    }
}