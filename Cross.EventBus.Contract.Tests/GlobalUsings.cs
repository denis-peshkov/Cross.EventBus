global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.Text.Json;
global using System.Threading;
global using System.Threading.Tasks;

global using Cross.EventBus.Contract.Extensions;
global using Cross.EventBus.Contract.Formatters;
global using Cross.EventBus.Contract.Integrations;
global using Cross.EventBus.Contract.Options;
global using Cross.EventBus.Contract.Tests.Common;
global using Cross.EventBus.Contract.Tests.Events;
global using CollidingEvents = Cross.EventBus.Contract.Tests.Events.Colliding;

global using FluentAssertions;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Moq;
global using NUnit.Framework;
global using Polly;
global using CategoryAttribute = NUnit.Framework.CategoryAttribute;
