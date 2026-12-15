using AstrologyMatches.Chat.Application.Dtos;
using AstrologyMatches.Chat.Domain;
using AutoMapper;

namespace AstrologyMatches.Chat.Application;

public class ChatMappingProfile : Profile
{
    public ChatMappingProfile()
    {
        CreateMap<Message, MessageDto>();
    }
}
