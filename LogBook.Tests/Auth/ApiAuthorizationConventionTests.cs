#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using LogBook.Controllers.Client;
using LogBook.Controllers.Statistics;
using LogBook.Core.Auth;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;

using Xunit;

namespace LogBook.Tests.Auth
{
    /// <summary>
    /// The API has no fallback policy, so new actions default to anonymous like the kiosk needs (Docs/Concepts/Authorization.md,
    /// section 5.3). This test is the code-review rule: every non-GET controller action either carries an Authorize policy or
    /// is listed here as a write the log book client must be able to make without a login.
    /// </summary>
    public sealed class ApiAuthorizationConventionTests
    {
        /// <summary>Kiosk writes: start/end a trip, report damage, add a participant. Adding to this list is a conscious decision.</summary>
        private static readonly HashSet<string> KioskWriteActions = new(StringComparer.Ordinal)
        {
            "BoatsController.ReportDamage",
        };

        [Fact]
        public void EveryWriteAction_IsEitherProtectedOrAnAllowedKioskWrite()
        {
            var controllers = typeof(MembersController).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract);

            var unlisted = new List<string>();
            foreach (var controller in controllers)
            {
                foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    var verbs = action.GetCustomAttributes<HttpMethodAttribute>().SelectMany(a => a.HttpMethods).ToList();
                    if (verbs.Count == 0 || verbs.All(v => v is "GET" or "HEAD" or "OPTIONS")) continue;

                    var name = $"{controller.Name}.{action.Name}";
                    var authorize = action.GetCustomAttribute<AuthorizeAttribute>() ?? controller.GetCustomAttribute<AuthorizeAttribute>();
                    if (authorize is not null)
                    {
                        Assert.Equal(Policies.AdminArea, authorize.Policy);
                        continue;
                    }
                    if (!KioskWriteActions.Contains(name)) unlisted.Add(name);
                }
            }

            Assert.True(unlisted.Count == 0,
                "Write actions without [Authorize(Policy = Policies.AdminArea)] that are not listed as kiosk writes: " + string.Join(", ", unlisted));
        }

        /// <summary>
        /// The statistics API (Docs/StatisticsApi.md) is the one part of /api that is not for the anonymous kiosk: every controller
        /// in Controllers/Statistics carries the StatisticsApi policy, so a new endpoint cannot slip out without the API key.
        /// </summary>
        [Fact]
        public void EveryStatisticsController_RequiresTheApiKey()
        {
            var controllers = typeof(StatisticsController).Assembly.GetTypes()
                .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && t.Namespace == typeof(StatisticsController).Namespace)
                .ToList();

            Assert.NotEmpty(controllers);
            foreach (var controller in controllers)
            {
                var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();
                Assert.True(authorize is not null, controller.Name + " has no [Authorize] attribute");
                Assert.Equal(Policies.StatisticsApi, authorize!.Policy);
            }
        }
    }
}
