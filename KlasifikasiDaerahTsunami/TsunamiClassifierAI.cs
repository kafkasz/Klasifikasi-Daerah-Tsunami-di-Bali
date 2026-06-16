using System;

namespace KlasifikasiDaerahTsunami
{
    public class PredictionResult
    {
        public double RawAnnOutput { get; set; }
        public double RiskScore { get; set; }
        public string RiskStatus { get; set; } = string.Empty;
        public double MuAman { get; set; }
        public double MuWaspada { get; set; }
        public double MuSiaga { get; set; }
        public double MuBahaya { get; set; }
    }

    public static class TsunamiClassifierAI
    {
        // Weights and Biases of pre-trained Neural Network
        private static readonly double[,] WeightsIH = new double[4, 4]
        {
            { 4.0, 0.0, 0.0, 1.0 }, // Jarak
            { 0.0, 4.0, 0.0, 1.0 }, // Elevasi
            { 0.0, 0.0, 3.0, 1.0 }, // Kepadatan
            { 0.0, 0.0, 0.0, 2.0 }  // Evakuasi
        };

        private static readonly double[] BiasH = new double[4] { -2.0, -2.0, -1.5, -2.5 };
        private static readonly double[] WeightsHO = new double[4] { 3.0, 2.5, 1.5, 1.0 };
        private static readonly double BiasO = -4.0;

        private static double Sigmoid(double z)
        {
            return 1.0 / (1.0 + Math.Exp(-z));
        }

        public static PredictionResult Predict(double jarakKm, double elevasiM, double kepadatanPerKm2, string kualitasEvakuasi)
        {
            // 1. Normalization
            // Jarak: 0km -> 1.0 (tinggi), >=20km -> 0.0 (rendah)
            double x1 = 1.0 - Math.Min(1.0, jarakKm / 20.0);
            
            // Elevasi: 0m -> 1.0 (tinggi), >=100m -> 0.0 (rendah)
            double x2 = 1.0 - Math.Min(1.0, elevasiM / 100.0);
            
            // Kepadatan: 0 -> 0.0 (rendah), >=10000 -> 1.0 (tinggi)
            double x3 = Math.Min(1.0, kepadatanPerKm2 / 10000.0);
            
            // Evakuasi: Buruk -> 1.0, Kurang -> 0.7, Sedang -> 0.4, Baik -> 0.0
            double x4 = 0.0;
            if (kualitasEvakuasi.Equals("Buruk", StringComparison.OrdinalIgnoreCase)) x4 = 1.0;
            else if (kualitasEvakuasi.Equals("Kurang", StringComparison.OrdinalIgnoreCase)) x4 = 0.7;
            else if (kualitasEvakuasi.Equals("Sedang", StringComparison.OrdinalIgnoreCase)) x4 = 0.4;
            else if (kualitasEvakuasi.Equals("Baik", StringComparison.OrdinalIgnoreCase)) x4 = 0.0;

            // 2. Feedforward Artificial Neural Network (ANN)
            double[] input = { x1, x2, x3, x4 };
            double[] hidden = new double[4];
            for (int j = 0; j < 4; j++)
            {
                double sum = 0;
                for (int i = 0; i < 4; i++)
                {
                    sum += input[i] * WeightsIH[i, j];
                }
                hidden[j] = Sigmoid(sum + BiasH[j]);
            }

            double outputSum = 0;
            for (int j = 0; j < 4; j++)
            {
                outputSum += hidden[j] * WeightsHO[j];
            }
            double rawAnnOutput = Sigmoid(outputSum + BiasO);

            // Map [0.0, 1.0] sigmoid output to Risk Score [1.0, 10.0]
            double riskScore = 1.0 + (9.0 * rawAnnOutput);

            // 3. Fuzzy Logic Classification
            // Himpunan AMAN
            double muAman = 0.0;
            if (riskScore <= 2.5) muAman = 1.0;
            else if (riskScore > 2.5 && riskScore < 4.5) muAman = (4.5 - riskScore) / 2.0;

            // Himpunan WASPADA
            double muWaspada = 0.0;
            if (riskScore > 2.5 && riskScore <= 4.5) muWaspada = (riskScore - 2.5) / 2.0;
            else if (riskScore > 4.5 && riskScore < 6.5) muWaspada = (6.5 - riskScore) / 2.0;

            // Himpunan SIAGA
            double muSiaga = 0.0;
            if (riskScore > 4.5 && riskScore <= 6.5) muSiaga = (riskScore - 4.5) / 2.0;
            else if (riskScore > 6.5 && riskScore < 8.5) muSiaga = (8.5 - riskScore) / 2.0;

            // Himpunan BAHAYA
            double muBahaya = 0.0;
            if (riskScore >= 8.5) muBahaya = 1.0;
            else if (riskScore > 6.5 && riskScore < 8.5) muBahaya = (riskScore - 6.5) / 2.0;

            // Cari kategori dengan nilai keanggotaan tertinggi (Maximum Membership)
            string status = "AMAN";
            double maxMembership = muAman;

            if (muWaspada > maxMembership)
            {
                status = "WASPADA";
                maxMembership = muWaspada;
            }
            if (muSiaga > maxMembership)
            {
                status = "SIAGA";
                maxMembership = muSiaga;
            }
            if (muBahaya > maxMembership)
            {
                status = "BAHAYA";
                maxMembership = muBahaya;
            }

            return new PredictionResult
            {
                RawAnnOutput = rawAnnOutput,
                RiskScore = riskScore,
                RiskStatus = status,
                MuAman = muAman,
                MuWaspada = muWaspada,
                MuSiaga = muSiaga,
                MuBahaya = muBahaya
            };
        }
    }
}
