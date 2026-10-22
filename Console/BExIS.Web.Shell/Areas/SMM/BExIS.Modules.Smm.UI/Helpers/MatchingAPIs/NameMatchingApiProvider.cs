using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    public class NameMatchingApiProvider
    {
        private readonly Dictionary<string, NameMatchingApiBase> _apiRegistry;

        public NameMatchingApiProvider()
        {
            // NOTE: maybe different shared client here? I don't really understand this
            var sharedClient = HttpClientRegistry.SharedClient;

            var apiList = new List<NameMatchingApiBase>
            {
                // TODO: Add new APIs here
                new NameCLBApi(sharedClient),
            };

            // Register available APIs here
            _apiRegistry = apiList.ToDictionary(
                api => api.Identifier,
                api => api,
                StringComparer.OrdinalIgnoreCase
            );
        }

        public NameMatchingApiBase GetApi(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
                throw new ArgumentException("API identifier cannot be null or empty.", nameof(identifier));
            if (_apiRegistry.TryGetValue(identifier, out var api))
            {
                return api;
            }
            throw new KeyNotFoundException($"No matching API found for identifier: {identifier}");
        }

        // Resolves the options for a given API identifier and options payload
        public INameApiOptions ResolveOptions(string apiIdentifier, JObject options)
        {
            if (options == null) return null;
            if (string.IsNullOrWhiteSpace(apiIdentifier))
                throw new ArgumentException("API identifier cannot be null or empty.", nameof(apiIdentifier));

            NameMatchingApiBase api;
            try
            {
                api = GetApi(apiIdentifier);
            }
            catch (KeyNotFoundException)
            {
                // unknown api -> keep raw
                return new NameGenericOptions { Raw = options };
            }

            var targetType = api?.OptionsType;
            if (targetType != null)
            {
                try
                {
                    var typed = (INameApiOptions)options.ToObject(targetType);
                    Validate(typed);
                    return typed;
                }
                catch (JsonException ex)
                {
                    throw new ArgumentException("Invalid JSON for options payload.", ex);
                }
            }

            return new NameGenericOptions { Raw = options };
        }

        // Validates an options object using data annotations
        private static void Validate(object obj)
        {
            if (obj == null) return;
            var ctx = new ValidationContext(obj);
            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(obj, ctx, results, true))
            {
                throw new ValidationException(results.First().ErrorMessage);
            }
        }
    }
}