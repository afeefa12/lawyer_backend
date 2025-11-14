using Microsoft.AspNetCore.Mvc;
using projectNew.Models;
using projectNew.Service.ClientService;
using projectNew.Services;

namespace projectNew.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClientsController : ControllerBase
    {
        private readonly IClientService _clientService;

        public ClientsController(IClientService clientService)
        {
            _clientService = clientService;
        }

        // GET: api/clients
        [HttpGet]
        public async Task<IActionResult> GetAllClients()
        {
            var clients = await _clientService.GetAllClientsAsync();

            if (clients == null || !clients.Any())
                return NotFound(new { message = "No clients found" });

            return Ok(clients);
        }

        // GET: api/clients/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetClientById(int id)
        {
            var client = await _clientService.GetClientByIdAsync(id);

            if (client == null)
                return NotFound(new { message = "Client not found" });

            return Ok(client);
        }
    }
}

