using System.Threading.Tasks;

namespace KarnelTravelGuide.Services
{
  public class MockPaymentService
  {
    public async Task<bool> ProcessPaymentAsync(string bankDetails, decimal amount)
    {
      // Simulate payment processing
      await Task.Delay(1000); // Simulate async work
      if (amount <= 0)
      {
        return false;
      }

      // Simulate success for valid bankDetails
      if (string.IsNullOrEmpty(bankDetails))
      {
        return false;
      }

      return true;
    }
  }
}
