namespace KlasifikasiDaerahTsunami
{
    public class TsunamiArea
    {
        public string Kabupaten { get; set; } = string.Empty;
        public string Nama { get; set; } = string.Empty;
        public double JarakPantai { get; set; }
        public double Ketinggian { get; set; }
        public double Kepadatan { get; set; }
        public string Evakuasi { get; set; } = string.Empty;
    }

    public class TsunamiAreaDisplay
    {
        public string Kabupaten { get; set; } = string.Empty;
        public string Nama { get; set; } = string.Empty;
        public double JarakPantai { get; set; }
        public double Ketinggian { get; set; }
        public double Kepadatan { get; set; }
        public string Evakuasi { get; set; } = string.Empty;

        public double RiskScore { get; set; }
        public string RiskStatus { get; set; } = string.Empty;
        public string BadgeColor { get; set; } = "#E2E8F0";
        public string BadgeTextColor { get; set; } = "#475569";
        public string FormattedDetails { get; set; } = string.Empty;
    }
}