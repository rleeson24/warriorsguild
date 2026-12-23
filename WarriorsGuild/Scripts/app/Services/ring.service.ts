namespace WarriorsGuild {
    export class RingService {
        ringUrl: string = '/api/rings';
        ringStatusUrl: string = '/api/ringstatus';
        proofOfCompletionUrl: string = '/api/ringstatus/proofofcompletion';

        getRings = (success: (parm: Ring[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: this.ringUrl,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPublicRing = (success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/public`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getRingDetail = (ringId: string, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/${ringId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        retrieveRingRequirements = (ringId: string, success: (parm: RingRequirement[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/${ringId}/requirements`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getCompletedRings = (success: (parm: Ring[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/completed`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getCompletedRingsForUser = (warriorId: string, success: (parm: Ring[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/byuser/${warriorId}/completed`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPinnedRings = (success: (parm: PinnedRing[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/pinned`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getActivePinnedRings = (success: (parm: PinnedRing[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/pinned/active`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPinnedRingsForUser = (warriorId: string, success: (parm: Ring[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringUrl}/byuser/${warriorId}/pinned`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getUnassignedRings = (success: (parm: MinimumRingDetail[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringStatusUrl}/unassigned`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPendingApproval = (ringId: string, success: (parm: PendingRingApproval) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringStatusUrl}/${ringId}/pendingapproval`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        getPendingApprovalsForUser = (userId: string, success: (parm: PendingRingApproval[]) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.get({
                url: `${this.ringStatusUrl}/pendingapprovals/${userId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        create = (model: { Name: string, Description: string, Type: number }, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: this.ringUrl,
                data: ko.toJSON(model),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        update = (ringId: string, model: any, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.put({
                url: `${this.ringUrl}/${ringId}`,
                data: ko.toJSON(model),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        updateRequirements = (ringId: string, requirements: any[], success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.put({
                url: `${this.ringUrl}/${ringId}/requirements`,
                data: ko.toJSON(requirements),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        saveNewRingOrder = (ringOrder: { Id: string, Index: number }[], success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                async: false,
                timeout: 5000,
                url: `${this.ringUrl}/order`,
                data: ko.toJSON(ringOrder),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        markRequirementComplete = (ringId: string, ringRequirementId: string, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.ringStatusUrl}/recordcompletion`,
                data: ko.toJSON({ RingRequirementId: ringRequirementId, RingId: ringId }),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        revertCompletion = (ringId: string, ringRequirementId: string, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.delete({
                url: this.ringStatusUrl,
                data: ko.toJSON({ RingRequirementId: ringRequirementId, RingId: ringId }),
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        pinRing = (ringId: string, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.ringUrl}/pin/${ringId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        unpinRing = (ringId: string, success: (parm: Ring) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.ringUrl}/unpin/${ringId}`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        submitForApproval = (ringId: string, success: (parm: any) => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.ringStatusUrl}/${ringId}/submitforapproval`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        returnToWarrior = (approvalRecordId: string, success: () => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.ringStatusUrl}/${approvalRecordId}/return?reason=test`,
                contentType: "application/json; charset=utf-8",
                success: success,
                error: error
            });
        }

        confirmRingCompletion = (approvalRecordId: string, success: () => void, error: (parm: JQueryXHR) => void): void => {
            WarriorsGuild.serviceBase.post({
                url: `${this.ringStatusUrl}/${approvalRecordId}/approveprogress`,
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
