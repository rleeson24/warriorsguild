namespace WarriorsGuild {
    export class RankService {
        rankUrl: string = '/api/ranks';
        rankStatusUrl: string = '/api/rankstatus';
        proofOfCompletionUrl: string = '/api/rankstatus/proofofcompletion';

        getRanks = (success: (parm: Rank[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: this.rankUrl,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPublicRank = (success: (parm: Rank) => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankUrl}/public`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getRankDetail = (rankId: string, success: (parm: Rank) => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.get({
                url: this.rankUrl + '/' + rankId,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getCurrentAndWorkingRank = (success: (parm: MyRankViewModel) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankUrl}/mine`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getCurrentAndWorkingRankForUser = (userId: string, success: (parm: MyRankViewModel) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankUrl}/byuser/${userId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        retrieveRankRequirements = (rankId: string, success: (parm: RankRequirement[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankUrl}/${rankId}/requirements`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPendingApprovals = (rankId: string, success: (parm: PendingRankApproval[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankStatusUrl}/approvalsforrank/${rankId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPendingApproval = (success: (parm: PendingRankApproval) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankStatusUrl}/pendingapproval`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPendingApprovalForUser = (userId: string, success: (parm: PendingRankApproval) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.rankStatusUrl}/pendingapproval/${userId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        markRequirementComplete = (rankId: string, rankRequirementId: string, success: (rank: Rank) => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.post({
                url: `${this.rankStatusUrl}/recordcompletion`,
                data: ko.toJSON({ RankRequirementId: rankRequirementId, RankId: rankId }),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        markRequirementCompleteByGuardian = (rankId: string, rankRequirementId: string, success: (rank: Rank) => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.post({
                url: `${this.rankStatusUrl}/recordcompletionasguardian`,
                data: ko.toJSON({ RankRequirementId: rankRequirementId, RankId: rankId }),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        revertCompletion = (rankId: string, rankRequirementId: string, success: (rank: Rank) => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.delete({
                url: this.rankStatusUrl,
                data: ko.toJSON({ RankRequirementId: rankRequirementId, RankId: rankId }),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        create = (model: { Name: string, Description: string }, success: (parm: Rank) => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.post({
                url: this.rankUrl,
                data: ko.toJSON(model),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        update = (model: {
                Id: string, Name: string, Description: string, Requirements: {
                    RankId: string,
                    ActionToComplete: string,
                    Weight: number,
                    ImageUploaded: Date,
                    Index: number,
                    CrossesToComplete: { id: string }[]
                }[]
            }, success: () => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.put({
                url: `${this.rankUrl}/${model.Id}`,
                data: ko.toJSON(model),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        updateRequirements = (rankId: string, requirements: any[], success: () => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.put({
                url: `${this.rankUrl}/${rankId}/requirements`,
                data: ko.toJSON(requirements),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        saveNewRankOrder = (rankOrder: { Id: string, Index: number }[], success: () => void, error: (parm: JQueryXHR) => void) => {
            WarriorsGuild.serviceBase.post({
                async: false,
                timeout: 5000,
                url: `${this.rankUrl}/order`,
                data: ko.toJSON(rankOrder),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        submitForApproval = (rankId: string, success: (parm: any) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.rankStatusUrl}/submitforapproval/${rankId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        returnToWarrior = (approvalRecordId: string, reasonForReturn: string, success: () => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.rankStatusUrl}/${approvalRecordId}/return?reason=${reasonForReturn}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        recallRequest = (approvalRecordId: string, success: () => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.rankStatusUrl}/${approvalRecordId}/return`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        confirmRankCompletion = (approvalRecordId: string, success: () => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.rankStatusUrl}/${approvalRecordId}/approveprogress`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getProofOfCompletionKey = (attachmentId: string, success: (oneTimeAccessToken: string) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.proofOfCompletionUrl}/oneusefilekey/${attachmentId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        openProofOfCompletionFile = (oneTimeAccessToken: string): void => {
            window.open(`${this.proofOfCompletionUrl}/${oneTimeAccessToken}`);
        }
    }
}
(function __wgMerge__(g: any, ns: any) { g.WarriorsGuild = g.WarriorsGuild || {}; for (var k in ns) g.WarriorsGuild[k] = (ns as any)[k]; })(typeof globalThis !== 'undefined' ? globalThis : window, WarriorsGuild);
export {};
