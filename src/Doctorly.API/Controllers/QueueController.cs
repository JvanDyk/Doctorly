using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Doctorly.Domain.Entities.Queue;
using Doctorly.Domain.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Doctorly.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class QueueController : ControllerBase
    {
        private readonly IQueueRepository _queueRepository;

        public QueueController(IQueueRepository queueRepository)
        {
            _queueRepository = queueRepository ?? throw new ArgumentNullException(nameof(queueRepository));
        }

        [HttpGet("pending")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<QueueMessageDto>>> GetPendingMessages(int limit = 10)
        {
            var messages = await _queueRepository.GetPendingMessagesAsync(limit);
            return Ok(messages.Select(MapToDto).ToList());
        }

        [HttpPost("consume")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<ActionResult<QueueMessageDto>> ConsumeNextMessage()
        {
            var messages = await _queueRepository.GetPendingMessagesAsync(1);
            var message = messages.FirstOrDefault();

            if (message == null)
            {
                return NoContent();
            }

            message.Status = QueueStatus.Processing;
            await _queueRepository.UpdateAsync(message);

            return Ok(MapToDto(message));
        }

        [HttpPost("{id}/complete")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CompleteMessage(Guid id)
        {
            var message = await _queueRepository.GetByIdAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            message.Status = QueueStatus.Completed;
            await _queueRepository.UpdateAsync(message);

            await _queueRepository.AddHistoryAsync(new QueueHistory
            {
                QueueMessageId = message.Id,
                MessageType = message.MessageType,
                Payload = message.Payload,
                Status = QueueStatus.Completed,
                ProcessedAt = DateTime.UtcNow
            });

            return Ok();
        }

        [HttpPost("{id}/fail")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> FailMessage(Guid id, [FromBody] FailMessageRequest request)
        {
            var message = await _queueRepository.GetByIdAsync(id);
            if (message == null)
            {
                return NotFound();
            }

            message.RetryCount++;
            message.ErrorMessage = request?.ErrorMessage;

            if (message.RetryCount >= message.MaxRetries)
            {
                message.Status = QueueStatus.Failed;
            }
            else
            {
                message.Status = QueueStatus.Pending;
                message.ScheduledAt = DateTime.UtcNow.AddSeconds(Math.Pow(2, message.RetryCount));
            }

            await _queueRepository.UpdateAsync(message);

            await _queueRepository.AddHistoryAsync(new QueueHistory
            {
                QueueMessageId = message.Id,
                MessageType = message.MessageType,
                Payload = message.Payload,
                Status = message.Status,
                ProcessedAt = DateTime.UtcNow,
                ErrorMessage = request?.ErrorMessage
            });

            return Ok();
        }

        [HttpGet("statistics")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<QueueStatisticsDto>> GetStatistics()
        {
            var pending = await _queueRepository.GetPendingMessagesAsync(int.MaxValue);
            var history = await _queueRepository.GetHistoryByMessageIdAsync(Guid.Empty);
            var failedNotifications = await _queueRepository.GetRetryableFailedNotificationsAsync();

            return Ok(new QueueStatisticsDto
            {
                PendingCount = pending.Count(),
                HistoryCount = history.Count(),
                FailedNotificationsCount = failedNotifications.Count()
            });
        }

        private QueueMessageDto MapToDto(QueueMessage message)
        {
            return new QueueMessageDto
            {
                Id = message.Id,
                MessageType = message.MessageType,
                Payload = message.Payload,
                Status = (int)message.Status,
                RetryCount = message.RetryCount,
                MaxRetries = message.MaxRetries,
                ErrorMessage = message.ErrorMessage,
                CreatedAt = message.CreatedAt,
                ScheduledAt = message.ScheduledAt,
                ProcessedAt = message.ProcessedAt
            };
        }
    }

    public class QueueMessageDto
    {
        public Guid Id { get; set; }
        public string MessageType { get; set; }
        public string Payload { get; set; }
        public int Status { get; set; }
        public int RetryCount { get; set; }
        public int MaxRetries { get; set; }
        public string ErrorMessage { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
    }

    public class FailMessageRequest
    {
        public string ErrorMessage { get; set; }
    }

    public class QueueStatisticsDto
    {
        public int PendingCount { get; set; }
        public int HistoryCount { get; set; }
        public int FailedNotificationsCount { get; set; }
    }
}
