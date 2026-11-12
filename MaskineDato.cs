namespace CeetecTimer
{
    public class MaskineDato
    {
        // Properties of the MaskineDato class
        public required string maskineNavn { get; set; } // The name of the machine
        public required string dato { get; set; } // The date associated with the machine data   
        public decimal weightResult { get; set; } // The result of the weight measurement
        public decimal lowerLimit { get; set; } // The lower limit for the weight measurement
        public decimal paintTarget { get; set; } // The target paint weight
        public decimal upperLimit { get; set; } // The upper limit for the weight measurement             
        public decimal weight11 { get; set; } // The weight measurement for the first Weight  
        public decimal weight12 { get; set; } // The weight measurement for the second Weight
        public decimal weightSum11_12 { get; set; } // The sum of the weight measurements for the first and second Weights
        public decimal weight21 { get; set; } // The weight measurement for the third Weight
        public decimal weight22 { get; set; } // The weight measurement for the fourth Weight
        public decimal weightSum21_22 { get; set; } // The sum of the weight measurements for the third and fourth Weights

        // Override the ToString method to provide a string representation of the MaskineDato object
        public override string ToString()
        {
            return "MaskineDato: navn {0} dato {1} result {2} lower limit {3} paint target {4} upper limit {5} weight11 {6} weight12 {7} weightSum11_12 {8} weight21 {9} weight22 {10} weightSum21_22 {11}".Replace("{0}", maskineNavn)
                .Replace("{1}", dato)
                .Replace("{2}", weightResult.ToString())
                .Replace("{3}", lowerLimit.ToString())
                .Replace("{4}", paintTarget.ToString())
                .Replace("{5}", upperLimit.ToString())
                .Replace("{6}", weight11.ToString())
                .Replace("{7}", weight12.ToString())
                .Replace("{8}", weightSum11_12.ToString())
                .Replace("{9}", weight21.ToString())
                .Replace("{10}", weight22.ToString())
                .Replace("{11}", weightSum21_22.ToString());
        }
    }
}
