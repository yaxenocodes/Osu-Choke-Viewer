using System.Collections.Generic;
using System;
using System.Linq;

static class ProfileMath
{
    public static double WeightedTotal(List<double> pps)
    {
        var sorted = pps.OrderByDescending(p => p).ToList();
        double total = 0;
        for (int i = 0; i < sorted.Count; i++)
        {
            total += sorted[i] * Math.Pow(0.95, i);
        }
        return total;
    }
}