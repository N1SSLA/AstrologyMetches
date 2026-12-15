using AstrologyMatches.Notifications.Application.Dtos;
using AstrologyMatches.Notifications.Domain;
using AutoMapper;

namespace AstrologyMatches.Notifications.Application;

public class NotificationsMappingProfile : Profile
{
    public NotificationsMappingProfile()
    {
        CreateMap<Notification, NotificationDto>();
    }
}
