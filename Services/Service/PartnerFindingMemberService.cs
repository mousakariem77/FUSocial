using Microsoft.Extensions.Logging;
using Models;
using Repository.IRepository;
using Services.IService;

namespace Services.Service;

public class PartnerFindingMemberService : IPartnerFindingMemberService
{
    private readonly ILogger<PartnerFindingMemberService> _logger;
    private readonly IPartnerFindingMemberRepository _partnerFindingMemberRepository;
    private readonly IPartnerFindingRepository _partnerFindingRepository;

    public PartnerFindingMemberService(
        IPartnerFindingMemberRepository partnerFindingMemberRepository,
        IPartnerFindingRepository partnerFindingRepository,
        ILogger<PartnerFindingMemberService> logger)
    {
        _partnerFindingMemberRepository = partnerFindingMemberRepository;
        _partnerFindingRepository = partnerFindingRepository;
        _logger = logger;
    }

    public async Task<PartnerFindingPostMember> CreatePartnerFindingMemberService(
        PartnerFindingPostMember partnerFindingPostMember)
    {
        try
        {
            var result =
                await _partnerFindingMemberRepository.CreatePartnerFindingMemberAsync(partnerFindingPostMember);
            _logger.LogInformation("Created PartnerFindingPostMember with ID {MemberId}",
                result.PartnerFindingPostMemberId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error while creating PartnerFindingPostMember for PostId {PostId} and UserId {UserId}",
                partnerFindingPostMember?.PartnerFindingPostId, partnerFindingPostMember?.UserId);
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> CreateListPartnerFindingMemberService(
        List<PartnerFindingPostMember> listMember)
    {
        try
        {
            var result = await _partnerFindingMemberRepository.CreateListPartnerFindingMemberAsync(listMember);
            _logger.LogInformation("Created {Count} PartnerFindingPostMembers", result.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while creating list of PartnerFindingPostMembers");
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberService()
    {
        try
        {
            var result = await _partnerFindingMemberRepository.GetListPartnerFindingMemberAsync();
            _logger.LogInformation("Retrieved all PartnerFindingPostMembers");
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving all PartnerFindingPostMembers");
            throw;
        }
    }

    public async Task<List<PartnerFindingPostMember>> GetListPartnerFindingMemberByPostIdService(long findingPostId)
    {
        try
        {
            var result = await _partnerFindingMemberRepository.GetListPartnerFindingMemberByPostIdAsync(findingPostId);
            _logger.LogInformation("Retrieved {Count} PartnerFindingPostMembers for PostId {PostId}",
                result.Count, findingPostId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving PartnerFindingPostMembers for PostId {PostId}", findingPostId);
            throw;
        }
    }

    public async Task<PartnerFindingPostMember> GetPartnerFindingMemberByPostIdService(long findingPostId)
    {
        try
        {
            var result = await _partnerFindingMemberRepository.GetPartnerFindingMemberByPostIdAsync(findingPostId);
            _logger.LogInformation("Retrieved PartnerFindingPostMember with PostId {PostId}", findingPostId);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving PartnerFindingPostMember with PostId {PostId}", findingPostId);
            throw;
        }
    }

    public async Task DeletePartnerFindingMemberService(long findingPostId, long userId)
    {
        try
        {
            await _partnerFindingMemberRepository.DeletePartnerFindingMemberAsync(findingPostId, userId);
            _logger.LogInformation("Deleted PartnerFindingPostMember with PostId {PostId} and UserId {UserId}",
                findingPostId, userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error while deleting PartnerFindingPostMember with PostId {PostId} and UserId {UserId}",
                findingPostId, userId);
            throw;
        }
    }

    public async Task DeletePartnerFindingMemberByPostIdService(long findingPostId)
    {
        try
        {
            await _partnerFindingMemberRepository.DeletePartnerFindingMemberByPostIdAsync(findingPostId);
            _logger.LogInformation("Deleted all PartnerFindingPostMembers for PostId {PostId}", findingPostId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while deleting PartnerFindingPostMembers for PostId {PostId}", findingPostId);
            throw;
        }
    }

    public async Task<PartnerFindingPostMember> UpdateRolePartnerFindingMemberByPostIdService(long findingPostId,
        long userId, string role)
    {
        try
        {
            var result =
                await _partnerFindingMemberRepository.UpdateRolePartnerFindingMemberByPostIdAsync(findingPostId, userId,
                    role);
            _logger.LogInformation("Updated role of PartnerFindingPostMember {MemberId} to {Role}",
                result.PartnerFindingPostMemberId, role);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error while updating role of PartnerFindingPostMember with PostId {PostId} and UserId {UserId} to {Role}",
                findingPostId, userId, role);
            throw;
        }
    }

    public async Task<PartnerFindingPostMember> UpdateStatusPartnerFindingMemberByPostIdService(long findingPostId,
        long userId, string status)
    {
        try
        {
            var result =
                await _partnerFindingMemberRepository.UpdateStatusPartnerFindingMemberByPostIdAsync(findingPostId,
                    userId, status);
            _logger.LogInformation("Updated status of PartnerFindingPostMember {MemberId} to {Status}",
                result.PartnerFindingPostMemberId, status);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error while updating status of PartnerFindingPostMember with PostId {PostId} and UserId {UserId} to {Status}",
                findingPostId, userId, status);
            throw;
        }
    }

    public async Task<PartnerFindingPost> UpdatePartnerFindingPostWithMembersService(
        PartnerFindingPost partnerFindingPost,
        List<PartnerFindingPostMember> newMembers)
    {
        try
        {
            _logger.LogInformation("Starting update for PartnerFindingPost ID {PostId} with {MemberCount} members",
                partnerFindingPost.PartnerFindingPostId, newMembers?.Count ?? 0);

            // 1. Update the post basic information
            var updatedPost = await _partnerFindingRepository.UpdatePartnerFindingPostAsync(partnerFindingPost);

            // 2. Delete all existing members for this post
            await _partnerFindingMemberRepository.DeletePartnerFindingMemberByPostIdAsync(partnerFindingPost
                .PartnerFindingPostId);
            _logger.LogInformation("Removed all existing members from Post ID {PostId}",
                partnerFindingPost.PartnerFindingPostId);

            // 3. Add new members if any
            if (newMembers != null && newMembers.Count > 0)
            {
                // Set properties for all new members
                foreach (var member in newMembers)
                {
                    member.PartnerFindingPostId = partnerFindingPost.PartnerFindingPostId;
                    member.CreateAt = DateTime.Now;
                    member.UpdateAt = DateTime.Now;
                    member.Status = "Active";
                }

                await _partnerFindingMemberRepository.CreateListPartnerFindingMemberAsync(newMembers);
                _logger.LogInformation("Added {NewMemberCount} new members to Post ID {PostId}",
                    newMembers.Count, partnerFindingPost.PartnerFindingPostId);
            }

            _logger.LogInformation("Successfully updated PartnerFindingPost with ID {PostId}",
                updatedPost.PartnerFindingPostId);
            return updatedPost;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while updating PartnerFindingPost with members for ID {PostId}",
                partnerFindingPost?.PartnerFindingPostId);
            throw;
        }
    }
}