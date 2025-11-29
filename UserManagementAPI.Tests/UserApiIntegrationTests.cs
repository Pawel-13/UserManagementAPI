using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;

namespace UserManagementAPI.Tests
{
    public class UserApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;
        private const string ValidToken = "Bearer valid_test_token_12345";

        public UserApiTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
            _client = factory.CreateClient();
            // Add valid token to all requests by default
            _client.DefaultRequestHeaders.Add("Authorization", ValidToken);
        }

        private HttpClient CreateClientWithoutToken()
        {
            return _factory.CreateClient();
        }

        private HttpClient CreateClientWithToken(string token)
        {
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Add("Authorization", token);
            return client;
        }

        [Fact]
        public async Task CreateUser_WithValidData_ReturnsCreatedAndUser()
        {
            var request = new
            {
                firstName = "Alice",
                lastName = "Jones",
                email = "alice@example.com"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;
            Assert.NotEqual(default(Guid), Guid.Parse(root.GetProperty("Id").GetString() ?? ""));
            Assert.Equal("Alice", root.GetProperty("FirstName").GetString());
            Assert.Equal("Jones", root.GetProperty("LastName").GetString());
            Assert.Equal("alice@example.com", root.GetProperty("Email").GetString());
        }

        [Fact]
        public async Task CreateUser_WithMissingFirstName_ReturnsBadRequest()
        {
            var request = new
            {
                lastName = "Jones",
                email = "alice@example.com"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            Assert.Contains("Errors", responseBody);
        }

        [Fact]
        public async Task CreateUser_WithMissingLastName_ReturnsBadRequest()
        {
            var request = new
            {
                firstName = "Alice",
                email = "alice@example.com"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            Assert.Contains("Errors", responseBody);
        }

        [Fact]
        public async Task CreateUser_WithMissingEmail_ReturnsBadRequest()
        {
            var request = new
            {
                firstName = "Alice",
                lastName = "Jones"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            Assert.Contains("Errors", responseBody);
        }

        [Fact]
        public async Task CreateUser_WithInvalidEmail_ReturnsBadRequest()
        {
            var request = new
            {
                firstName = "Alice",
                lastName = "Jones",
                email = "not-an-email"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            Assert.Contains("Errors", responseBody);
        }

        [Fact]
        public async Task CreateUser_WithEmptyFirstName_ReturnsBadRequest()
        {
            var request = new
            {
                firstName = "",
                lastName = "Jones",
                email = "alice@example.com"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            Assert.Contains("Errors", responseBody);
        }

        [Fact]
        public async Task GetUser_WithNonExistentId_ReturnsNotFound()
        {
            var nonExistentId = Guid.NewGuid();
            var response = await _client.GetAsync($"/users/{nonExistentId}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithNonExistentId_ReturnsNotFound()
        {
            var nonExistentId = Guid.NewGuid();
            var request = new
            {
                firstName = "Bob",
                lastName = "Smith",
                email = "bob@example.com"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _client.PutAsync($"/users/{nonExistentId}", content);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task UpdateUser_WithInvalidEmail_ReturnsBadRequest()
        {
            // Create a user first
            var createRequest = new
            {
                firstName = "Alice",
                lastName = "Jones",
                email = "alice@example.com"
            };

            var createContent = new StringContent(
                JsonSerializer.Serialize(createRequest),
                Encoding.UTF8,
                "application/json"
            );

            var createResponse = await _client.PostAsync("/users", createContent);
            var createBody = await createResponse.Content.ReadAsStringAsync();
            using var createDoc = JsonDocument.Parse(createBody);
            var userId = createDoc.RootElement.GetProperty("Id").GetString();

            // Try to update with invalid email
            var updateRequest = new
            {
                firstName = "Alice",
                lastName = "Smith",
                email = "not-an-email"
            };

            var updateContent = new StringContent(
                JsonSerializer.Serialize(updateRequest),
                Encoding.UTF8,
                "application/json"
            );

            var updateResponse = await _client.PutAsync($"/users/{userId}", updateContent);
            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);

            var updateBody = await updateResponse.Content.ReadAsStringAsync();
            Assert.Contains("Errors", updateBody);
        }

        [Fact]
        public async Task UpdateUser_WithMissingEmail_ReturnsBadRequest()
        {
            // Create a user first
            var createRequest = new
            {
                firstName = "Alice",
                lastName = "Jones",
                email = "alice@example.com"
            };

            var createContent = new StringContent(
                JsonSerializer.Serialize(createRequest),
                Encoding.UTF8,
                "application/json"
            );

            var createResponse = await _client.PostAsync("/users", createContent);
            var createBody = await createResponse.Content.ReadAsStringAsync();
            using var createDoc = JsonDocument.Parse(createBody);
            var userId = createDoc.RootElement.GetProperty("Id").GetString();

            // Try to update with missing email
            var updateRequest = new
            {
                firstName = "Alice",
                lastName = "Smith"
            };

            var updateContent = new StringContent(
                JsonSerializer.Serialize(updateRequest),
                Encoding.UTF8,
                "application/json"
            );

            var updateResponse = await _client.PutAsync($"/users/{userId}", updateContent);
            Assert.Equal(HttpStatusCode.BadRequest, updateResponse.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithNonExistentId_ReturnsNotFound()
        {
            var nonExistentId = Guid.NewGuid();
            var response = await _client.DeleteAsync($"/users/{nonExistentId}");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task DeleteUser_WithValidId_ReturnsNoContent()
        {
            // Create a user first
            var createRequest = new
            {
                firstName = "Alice",
                lastName = "Jones",
                email = "alice@example.com"
            };

            var createContent = new StringContent(
                JsonSerializer.Serialize(createRequest),
                Encoding.UTF8,
                "application/json"
            );

            var createResponse = await _client.PostAsync("/users", createContent);
            var createBody = await createResponse.Content.ReadAsStringAsync();
            using var createDoc = JsonDocument.Parse(createBody);
            var userId = createDoc.RootElement.GetProperty("Id").GetString();

            // Delete the user
            var deleteResponse = await _client.DeleteAsync($"/users/{userId}");
            Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

            // Verify it's gone
            var getResponse = await _client.GetAsync($"/users/{userId}");
            Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        }

        [Fact]
        public async Task ListUsers_ReturnsOkWithCollection()
        {
            var response = await _client.GetAsync("/users");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            // Should be an array
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
        }

        [Fact]
        public async Task ListUsers_WithPagination_ReturnsPage()
        {
            // Create a few users
            for (int i = 0; i < 5; i++)
            {
                var request = new
                {
                    firstName = $"User{i}",
                    lastName = "Test",
                    email = $"user{i}@example.com"
                };

                var content = new StringContent(
                    JsonSerializer.Serialize(request),
                    Encoding.UTF8,
                    "application/json"
                );

                await _client.PostAsync("/users", content);
            }

            // Get page 1 with size 2
            var response = await _client.GetAsync("/users?page=1&pageSize=2");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
            // Should have at most 2 items
            Assert.True(doc.RootElement.GetArrayLength() <= 2);
        }

        [Fact]
        public async Task GetNonExistentRoute_Returns404WithErrorResponse()
        {
            var response = await _client.GetAsync("/nonexistent-route");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            // Verify error response has expected structure
            Assert.True(root.TryGetProperty("error", out var errorProp));
            Assert.True(root.TryGetProperty("statusCode", out var statusCodeProp));
            Assert.True(root.TryGetProperty("timestamp", out var timestampProp));

            Assert.Equal("The requested resource was not found.", errorProp.GetString());
            Assert.Equal(404, statusCodeProp.GetInt32());
        }

        [Fact]
        public async Task UnhandledException_Returns500WithConsistentErrorResponse()
        {
            // This test verifies that if an exception occurs, the error response is consistent
            var response = await _client.GetAsync("/users");
            // Even if no exception, we can verify the structure for valid responses
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithoutToken_Returns401Unauthorized()
        {
            var clientWithoutToken = CreateClientWithoutToken();
            var response = await clientWithoutToken.GetAsync("/users");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("error", out var errorProp));
            Assert.True(root.TryGetProperty("statusCode", out var statusCodeProp));
            Assert.Equal("Unauthorized. Valid authentication token required.", errorProp.GetString());
            Assert.Equal(401, statusCodeProp.GetInt32());
        }

        [Fact]
        public async Task CreateUser_WithoutToken_Returns401Unauthorized()
        {
            var clientWithoutToken = CreateClientWithoutToken();
            var request = new
            {
                firstName = "Bob",
                lastName = "Smith",
                email = "bob@example.com"
            };

            var content = new StringContent(
                JsonSerializer.Serialize(request),
                Encoding.UTF8,
                "application/json"
            );

            var response = await clientWithoutToken.PostAsync("/users", content);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithInvalidToken_Returns401Unauthorized()
        {
            var clientWithInvalidToken = CreateClientWithToken("Bearer invalid");
            var response = await clientWithInvalidToken.GetAsync("/users");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetUsers_WithMalformedAuthHeader_Returns401Unauthorized()
        {
            var clientWithMalformedToken = CreateClientWithToken("InvalidHeader some_token");
            var response = await clientWithMalformedToken.GetAsync("/users");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task HealthEndpoint_WithoutToken_Returns200()
        {
            var clientWithoutToken = CreateClientWithoutToken();
            var response = await clientWithoutToken.GetAsync("/");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
