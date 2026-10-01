using Bogus;
using TaskList.DTOs;
using System.Reflection;
using Xunit;
using Xunit.Abstractions; 
using FluentAssertions;
using TaskList.Repositories;
using NSubstitute;
using Microsoft.EntityFrameworkCore.InMemory;
using TaskList.Contexts;
using Microsoft.EntityFrameworkCore;
using TaskList.Services;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using TaskList.Mapping;
using Shouldly;

namespace TaskList.Tests.UnitTest;
public class ServiceTest
{
    private readonly Faker _faker = new("pt_BR");
    private readonly ITaskService _handler;
    CreateTaskDTO dto = new CreateTaskDTO{Title = "title", Description = "description"};

    public ServiceTest()
    {
        var dbContextOptions = new DbContextOptionsBuilder<TaskContext>();
        dbContextOptions.UseInMemoryDatabase("InMemoryTest");

        var taskContext = new TaskContext(dbContextOptions.Options);

        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<TaskProfile>();
        }, NullLoggerFactory.Instance);
        var mapper = config.CreateMapper();
        var taskRepository = new TaskRepository(taskContext, mapper);

        _handler = new TaskService(taskRepository);
    }
    
    [Fact]
    [Trait("Category", "db")]
    public async Task GivenValidData_ShouldReturnCreatedTask()
    {
        // Arrange
        
        var expectedTask = new ShowTaskDTO
        {
            Id = 1,
            Title = dto.Title,
            Description = dto.Description,
            Done = false,
            DateCreation = DateTime.UtcNow,
            DateEdition = DateTime.UtcNow
        };

        // Act
        var result = await _handler.CreateAsync(dto);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be(expectedTask.Title);
        result.Description.Should().Be(expectedTask.Description);
        result.Done.Should().Be(expectedTask.Done);
    }

    [Fact]
    [Trait("Category", "db")]
    public async Task GivenTaskCreated_ShouldReturnAllTasks()
    {
        // Arrange
        await _handler.CreateAsync(dto);
        await _handler.CreateAsync(dto);

        // Act
        var result = await _handler.GetAllAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCountGreaterThanOrEqualTo(2);
    }

    [Fact]
    [Trait("Category", "db")]
    public async Task GivenTaskId_ShouldReturnCorrectTask()
    {
        // Arrange 
        var task = await _handler.CreateAsync(dto);
        
        // Act
        var result = await _handler.GetByIdAsync(task.Id);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(task.Id);
    }

    [Fact]
    [Trait("Category", "db")]
    public async Task GivenTaskData_ShouldReturnUpdatedTask()
    {
        // Arrange
        var task = await _handler.CreateAsync(dto);
        UpdateTaskDTO updto = new UpdateTaskDTO{Id = task.Id, Title = "Updated Title", Description = "Updated Description"};

        // Act
        await _handler.UpdateAsync(updto);
        var result = await _handler.GetByIdAsync(task.Id);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(task.Id);
        result.Title.Should().Be(updto.Title);
        result.Description.Should().Be(updto.Description);
    }

    [Fact]
    [Trait("Category", "db")]
    public async Task GivenTaskId_ShouldDeleteTask()
    {
        // Arrange
        var task = await _handler.CreateAsync(dto);
        
        // Act
        var result = await _handler.DeleteAsync(task.Id);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    [Trait("Category", "db")]
    public async Task GivenTaskId_ShouldChangeStatus()
    {
        // Arrange
        var task = await _handler.CreateAsync(dto);
        
        // Act
        var result = await _handler.ChangeStatusAsync(task.Id, true);

        // Assert
        result.ShouldNotBeNull();
        result.Done.Should().BeTrue();
    }
}