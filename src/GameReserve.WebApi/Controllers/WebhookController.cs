using MediatR;
using Microsoft.AspNetCore.Mvc;
using Payments.Application.Commands;
using Stripe;

namespace GameReserve.WebApi.Controllers;
[ApiController]
[Route("webhook/stripe")]
public class WebhookController(IConfiguration configuration, ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> SendPayment()
    {
        var json = await new StreamReader(Request.Body).ReadToEndAsync();
        try
        {
            var stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                configuration["Stripe:Webhook"]
            );

            switch(stripeEvent.Type)
            {
                case "payment_intent.succeeded":

                    var succeededPayment = stripeEvent.Data.Object as PaymentIntent;
                    var successPaymentId = Guid.Parse(succeededPayment!.Metadata["paymentId"]);

                    await sender.Send(new ConfirmPaymentCommand(successPaymentId));

                break;
                case "payment_intent.payment_failed":

                    var failedPayment = stripeEvent.Data.Object as PaymentIntent;
                    var failedPaymentId = Guid.Parse(failedPayment!.Metadata["paymentId"]);

                    Console.WriteLine($"PAYMENT ID: {failedPaymentId}");

                    await sender.Send(new FailedPaymentCommand(failedPaymentId));
                break;
            }
            return Ok();
        }
        catch(StripeException)
        {
            return BadRequest();
        }
    }
}