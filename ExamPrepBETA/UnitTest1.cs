using ExamPrepBETA.DTO;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Reflection.Metadata;
using System.Text.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ExamPrepBETA
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:81";
        private const string Username = "Stefcho12";
        private const string Password = "stefcho12";

        private static RestClient client = null;
        private static string? lastfoodId;


        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                username = Username,
                password = Password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
            string token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");


            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        public static string foodId;

        [Test, Order(1)]
        public async Task CreateFood_ShouldReturnCreatedAndStoreFoodId()
        {
            var request = new RestRequest("/api/Food/Create", Method.Post);

            request.AddJsonBody(new FoodDTO
            {
                Name = "Test food",
                Description = "Food created by an automated test.",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);

            var responseData = JsonConvert.DeserializeObject<JObject>(response.Content);

            Assert.That(responseData["foodId"], Is.Not.Null);

            foodId = responseData["foodId"].ToString();
        }

        [Test, Order(2)]
        public async Task EditFoodTitle_ShouldSucceed()
        {
            Assert.That(foodId, Is.Not.Null.And.Not.Empty, "foodId is missing from Order(1)");

            var request = new RestRequest($"/api/Food/Edit/{foodId}", Method.Patch);
            request.AddHeader("Content-Type", "application/json-patch+json");

            var patchDocument = new[]
            {
        new
        {
            path = "/name",
            op = "replace",
            value = "Updated test food"
        }
    };

            request.AddParameter(
                "application/json-patch+json",
                JsonConvert.SerializeObject(patchDocument),
                ParameterType.RequestBody
            );

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllFoods_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Food/All", Method.Get);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);

            var foods = JsonConvert.DeserializeObject<JArray>(response.Content);

            Assert.That(foods, Is.Not.Null);
            Assert.That(foods, Is.Not.Empty);
        }
        [Test, Order(4)]
        public async Task DeleteEditedFood_ShouldSucceed()
        {
            Assert.That(foodId, Is.Not.Null.And.Not.Empty, "foodId is missing from Order(1)");

            var request = new RestRequest($"/api/Food/Delete/{foodId}", Method.Delete);

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Does.Contain("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateFoodWithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Food/Create", Method.Post);

            request.AddJsonBody(new FoodDTO
            {
                Name = "",
                Description = "",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingFood_ShouldReturnNotFound()
        {
            var nonExistingId = "00000000-0000-0000-0000-000000000000";
            var request = new RestRequest($"/api/Food/Edit/{nonExistingId}", Method.Patch);
            request.AddHeader("Content-Type", "application/json-patch+json");

            var patchDocument = new[]
            {
        new
        {
            path = "/name",
            op = "replace",
            value = "Edited food"
        }
    };

            request.AddParameter(
                "application/json-patch+json",
                JsonConvert.SerializeObject(patchDocument),
                ParameterType.RequestBody
            );

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Content, Does.Contain("No food revues..."));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingFood_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Food/Delete/{foodId}", Method.Delete);
            request.AddUrlSegment("foodId", "112233");

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Content, Does.Contain("Unable to delete this food revue!"));
        }

    }
}
