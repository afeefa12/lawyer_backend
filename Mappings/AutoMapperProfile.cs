using AutoMapper;
using projectNew.Dto;
using projectNew.Models;
using projectNew.Dtos.projectNew.Dtos;

namespace projectD.Mappings
{
    public class AutoMapperProfile : Profile
    {
        public AutoMapperProfile()
        {
            CreateMap<User, UserResponseDto>();
            CreateMap<UserRegisterDto, User>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore());

        }
    }
}