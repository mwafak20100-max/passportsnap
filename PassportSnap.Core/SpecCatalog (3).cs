namespace PassportSnap.Core;

/// <summary>Document photo specifications. Sizes are printed size unless the title says digital.</summary>
public static class SpecCatalog
{
    public static IReadOnlyList<PhotoSpec> All { get; } = Build();

    public static PhotoSpec Custom(double widthMm, double heightMm, int pxW, int pxH, long? maxBytes = null) => new()
    {
        Id = "custom", Title = "Custom size", Country = "Custom", Kind = "Custom",
        WidthMm = widthMm, HeightMm = heightMm,
        TargetWidthPx = pxW, TargetHeightPx = pxH,
        MaxFileBytes = maxBytes, IsCustom = true,
    };

    public static IEnumerable<PhotoSpec> Search(string? query)
    {
        if (string.IsNullOrWhiteSpace(query)) return All;
        var q = query.Trim();
        return All.Where(s =>
            s.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            s.Country.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            s.Kind.Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    static List<PhotoSpec> Build() => new()
    {
        new PhotoSpec
        {
            Id = "us-passport", Title = "United States passport", Country = "United States", Kind = "Passport",
            WidthMm = 50.8, HeightMm = 50.8, TargetWidthPx = 600, TargetHeightPx = 600,
            HeadMinRatio = 0.50, HeadMaxRatio = 0.69, EyeMinRatio = 0.31, EyeMaxRatio = 0.44,
            BackgroundNote = "Plain white or off-white background",
            SourceUrl = "https://travel.state.gov/content/travel/en/passports/how-apply/photos.html",
        },
        new PhotoSpec
        {
            Id = "us-visa", Title = "United States visa", Country = "United States", Kind = "Visa",
            WidthMm = 50.8, HeightMm = 50.8, TargetWidthPx = 600, TargetHeightPx = 600,
            HeadMinRatio = 0.50, HeadMaxRatio = 0.69, EyeMinRatio = 0.31, EyeMaxRatio = 0.44,
            BackgroundNote = "Plain white or off-white background",
            SourceUrl = "https://travel.state.gov/content/travel/en/us-visas/visa-information-resources/photos.html",
        },
        new PhotoSpec
        {
            Id = "us-dv-lottery", Title = "United States DV lottery entry", Country = "United States", Kind = "Visa",
            WidthMm = 50.8, HeightMm = 50.8, TargetWidthPx = 600, TargetHeightPx = 600,
            HeadMinRatio = 0.50, HeadMaxRatio = 0.69, EyeMinRatio = 0.31, EyeMaxRatio = 0.44,
            BackgroundNote = "Plain white or off-white background",
            MaxFileBytes = 240 * 1024,
            SourceUrl = "https://dvprogram.state.gov/",
        },
        new PhotoSpec
        {
            Id = "uk-passport", Title = "United Kingdom passport (print)", Country = "United Kingdom", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.64, HeadMaxRatio = 0.76, EyeMinRatio = 0.27, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain light-coloured background",
            SourceUrl = "https://www.gov.uk/photos-for-passports",
        },
        new PhotoSpec
        {
            Id = "uk-passport-digital", Title = "United Kingdom passport (digital upload)", Country = "United Kingdom", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 600, TargetHeightPx = 750,
            HeadMinRatio = 0.64, HeadMaxRatio = 0.76, EyeMinRatio = 0.27, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain light-coloured background",
            MaxFileBytes = 10 * 1024 * 1024,
            SourceUrl = "https://www.gov.uk/photos-for-passports",
        },
        new PhotoSpec
        {
            Id = "schengen-visa", Title = "Schengen visa", Country = "Schengen area", Kind = "Visa",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.70, HeadMaxRatio = 0.80, EyeMinRatio = 0.30, EyeMaxRatio = 0.40,
            BackgroundNote = "Plain light background",
            SourceUrl = "https://home-affairs.ec.europa.eu/policies/schengen-borders-and-visa/visa-policy_en",
        },
        new PhotoSpec
        {
            Id = "canada-passport", Title = "Canada passport", Country = "Canada", Kind = "Passport",
            WidthMm = 50, HeightMm = 70, TargetWidthPx = 591, TargetHeightPx = 827,
            HeadMinRatio = 0.443, HeadMaxRatio = 0.514, EyeMinRatio = 0.35, EyeMaxRatio = 0.45,
            BackgroundNote = "Plain white or light background",
            SourceUrl = "https://www.canada.ca/en/immigration-refugees-citizenship/services/canadian-passports/photos.html",
        },
        new PhotoSpec
        {
            Id = "australia-passport", Title = "Australia passport", Country = "Australia", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.71, HeadMaxRatio = 0.80, EyeMinRatio = 0.30, EyeMaxRatio = 0.40,
            BackgroundNote = "Plain light background",
            SourceUrl = "https://www.passports.gov.au/photo-guidelines",
        },
        new PhotoSpec
        {
            Id = "india-passport", Title = "India passport", Country = "India", Kind = "Passport",
            WidthMm = 51, HeightMm = 51, TargetWidthPx = 600, TargetHeightPx = 600,
            HeadMinRatio = 0.50, HeadMaxRatio = 0.69, EyeMinRatio = 0.31, EyeMaxRatio = 0.44,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://www.passportindia.gov.in/",
        },
        new PhotoSpec
        {
            Id = "china-visa", Title = "China visa", Country = "China", Kind = "Visa",
            WidthMm = 33, HeightMm = 48, TargetWidthPx = 390, TargetHeightPx = 567,
            HeadMinRatio = 0.58, HeadMaxRatio = 0.69, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://www.visaforchina.cn/",
        },
        new PhotoSpec
        {
            Id = "japan-passport", Title = "Japan passport", Country = "Japan", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.68, HeadMaxRatio = 0.76, EyeMinRatio = 0.30, EyeMaxRatio = 0.40,
            BackgroundNote = "Plain background, no shadow",
            SourceUrl = "https://www.mofa.go.jp/",
        },
        new PhotoSpec
        {
            Id = "brazil-passport", Title = "Brazil passport", Country = "Brazil", Kind = "Passport",
            WidthMm = 50, HeightMm = 70, TargetWidthPx = 591, TargetHeightPx = 827,
            HeadMinRatio = 0.45, HeadMaxRatio = 0.55, EyeMinRatio = 0.33, EyeMaxRatio = 0.45,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://www.gov.br/pf/pt-br",
        },
        new PhotoSpec
        {
            Id = "turkey-visa", Title = "Turkey visa", Country = "Turkey", Kind = "Visa",
            WidthMm = 50, HeightMm = 60, TargetWidthPx = 591, TargetHeightPx = 709,
            HeadMinRatio = 0.60, HeadMaxRatio = 0.72, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://www.evisa.gov.tr/",
        },
        new PhotoSpec
        {
            Id = "uae-visa", Title = "United Arab Emirates visa", Country = "United Arab Emirates", Kind = "Visa",
            WidthMm = 43, HeightMm = 55, TargetWidthPx = 508, TargetHeightPx = 650,
            HeadMinRatio = 0.60, HeadMaxRatio = 0.72, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://u.ae/",
        },
        new PhotoSpec
        {
            Id = "saudi-visa", Title = "Saudi Arabia visa", Country = "Saudi Arabia", Kind = "Visa",
            WidthMm = 40, HeightMm = 60, TargetWidthPx = 472, TargetHeightPx = 709,
            HeadMinRatio = 0.58, HeadMaxRatio = 0.70, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://visa.mofa.gov.sa/",
        },
        new PhotoSpec
        {
            Id = "nigeria-passport", Title = "Nigeria passport", Country = "Nigeria", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.60, HeadMaxRatio = 0.72, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://immigration.gov.ng/",
        },
        new PhotoSpec
        {
            Id = "pakistan-passport", Title = "Pakistan passport / NICOP", Country = "Pakistan", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.60, HeadMaxRatio = 0.72, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://www.nadra.gov.pk/",
        },
        new PhotoSpec
        {
            Id = "philippines-passport", Title = "Philippines passport", Country = "Philippines", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.60, HeadMaxRatio = 0.72, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain background",
            SourceUrl = "https://dfa.gov.ph/",
        },
        new PhotoSpec
        {
            Id = "indonesia-passport", Title = "Indonesia passport", Country = "Indonesia", Kind = "Passport",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.60, HeadMaxRatio = 0.72, EyeMinRatio = 0.30, EyeMaxRatio = 0.42,
            BackgroundNote = "Plain white background",
            SourceUrl = "https://imigrasi.go.id/",
        },
        new PhotoSpec
        {
            Id = "russia-visa", Title = "Russia visa", Country = "Russia", Kind = "Visa",
            WidthMm = 35, HeightMm = 45, TargetWidthPx = 413, TargetHeightPx = 531,
            HeadMinRatio = 0.70, HeadMaxRatio = 0.80, EyeMinRatio = 0.30, EyeMaxRatio = 0.40,
            BackgroundNote = "Plain light background",
            SourceUrl = "https://evisa.kdmid.ru/",
        },
    };
}
