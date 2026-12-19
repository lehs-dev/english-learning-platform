// Generated from EStudy.Api.v3.json. Do not edit.
export interface paths {
  '/api/v3/admin/classes/{classId}/profile': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getClassReviewDetail'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/editorial-topics': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listEditorialTopics'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/invitations': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listAdminInvites'];
    put?: never;
    post: operations['inviteAdmin'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/invitations/{id}/revoke': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post: operations['revokeAdminInvite'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/path-drafts': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listPathDrafts'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/vocabulary-imports': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listVocabularyImports'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/vocabulary-imports/{importId}/approval': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post: operations['approveVocabularyBatch'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/vocabulary-imports/{importId}/rows/{rowId}/entry': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post: operations['publishVocabularyEntry'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/admin/vocabulary-imports/{importId}/source': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['reviewVocabularySource'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/editor/knowledge': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listKnowledgeUnits'];
    put?: never;
    post: operations['createKnowledgeUnit'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/editor/lessons/{lessonId}/versions/{versionId}/knowledge': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getDraftKnowledge'];
    put?: never;
    post: operations['setDraftKnowledge'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/editor/sources': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listKnowledgeSources'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/invitations/accept': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post: operations['acceptAdminInvite'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/assessment': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getPlanAssessment'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/knowledge': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getMyKnowledge'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/knowledge/{unitId}': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getMyKnowledgeDetail'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/setup': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getLearningSetup'];
    put?: never;
    post: operations['completeLearningSetup'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/study-settings': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getStudySettings'];
    put?: never;
    post: operations['saveStudySettings'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/suggestions': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listStudyRecommendations'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/suggestions/{unitId}/dismiss': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get?: never;
    put?: never;
    post: operations['dismissStudyRecommendation'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/me/workspace': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['getWorkspaceOptions'];
    put?: never;
    post: operations['switchWorkspace'];
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/teacher/classes/{classId}/removed': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listRemovedLearners'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
  '/api/v3/teacher/topics': {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    get: operations['listTeacherTopics'];
    put?: never;
    post?: never;
    delete?: never;
    options?: never;
    head?: never;
    patch?: never;
    trace?: never;
  };
}
export type webhooks = Record<string, never>;
export interface components {
  schemas: never;
  responses: never;
  parameters: never;
  requestBodies: never;
  headers: never;
  pathItems: never;
}
export type $defs = Record<string, never>;
export interface operations {
  getClassReviewDetail: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        classId: string;
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            description: string;
            joinMode: string;
            lessons: number;
            maxLevel: string;
            minLevel: string;
            stamp: string;
            teacherName: string;
            title: string;
            topicName: string;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listEditorialTopics: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              title: string;
              topicId: string;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listAdminInvites: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              displayName: string;
              expiresAt: string;
              id: string;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  inviteAdmin: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          displayName: string;
          email: string;
          groupId: string;
          handle: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  revokeAdminInvite: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path: {
        id: string;
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': Record<string, never>;
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listPathDrafts: {
    parameters: {
      query?: {
        cursor?: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              accent: string | null;
              code: string;
              extendsPathId: string | null;
              groups: {
                cefr: string | null;
                items: {
                  dayHint: number | null;
                  lessonId: string;
                }[];
                skill: string | null;
                title: string;
                topicId: string | null;
              }[];
              kind: string;
              maxLevel: string;
              minLevel: string;
              pathId: string;
              pathKey: string;
              stamp: string;
              title: string;
              topicId: string | null;
              versionNo: number;
              vocabulary: {
                lessonIds: string[];
                level: string;
                topicIds: string[];
                wordId: string;
              }[];
            }[];
            nextCursor: string | null;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listVocabularyImports: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              /** @enum {string} */
              collection: 'Oxford3000' | 'Oxford5000';
              importId: string;
              pendingRows: number;
              totalRows: number;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  approveVocabularyBatch: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path: {
        importId: string;
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          expectedStamp: string;
          /** @enum {string} */
          level: '' | 'A1' | 'A2' | 'B1' | 'B2' | 'C1' | 'C2';
          q: string;
          topicId: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            approvedRows: number;
            createdEntries: number;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  publishVocabularyEntry: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path: {
        importId: string;
        rowId: string;
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          expectedStamp: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            senseId: string;
            wordId: string;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  reviewVocabularySource: {
    parameters: {
      query?: {
        cursor?: string;
        level?: string;
        limit?: number;
        q?: string;
        state?: string;
      };
      header?: never;
      path: {
        importId: string;
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            approvedRows: number;
            collection: string;
            items: {
              exampleEn: string | null;
              exampleVi: string | null;
              ipaUs: string | null;
              issues: string[];
              level: string;
              meaningVi: string | null;
              note: string | null;
              originalPart: string | null;
              partOfSpeech: string;
              rowId: string;
              sourceLabel: string;
              sourceNumber: string | null;
              stamp: string;
              state: string;
              topicIds: string[];
              wordId: string | null;
            }[];
            needsReviewRows: number;
            newEntries: number;
            nextCursor: string | null;
            readyRows: number;
            rejectedRows: number;
            reviewStamp: string;
            totalRows: number;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listKnowledgeUnits: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              assessable: number;
              kind: string;
              label: string;
              lessons: number;
              prerequisiteId: string | null;
              unitId: string;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  createKnowledgeUnit: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          /** @enum {string} */
          kind: 'Grammar' | 'Sense' | 'Phrase' | 'Sound';
          label: string;
          prerequisiteId?: string;
          sourceId?: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            unitId: string;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getDraftKnowledge: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        lessonId: string;
        versionId: string;
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              errorPattern: string | null;
              mode: string;
              position: number;
              relation: string;
              unitId: string;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  setDraftKnowledge: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path: {
        lessonId: string;
        versionId: string;
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          errorPattern?: string;
          expectedStamp: string;
          /** @enum {string} */
          mode:
            | 'Typing'
            | 'Dictation'
            | 'Shadowing'
            | 'Quiz'
            | 'ViEn'
            | 'EnVi'
            | 'Flashcards'
            | 'Deep'
            | 'ListenSpeak'
            | 'Standard'
            | 'Read';
          position: number;
          /** @enum {string} */
          relation: 'Target' | 'Support' | 'Mention' | 'Remove';
          unitId: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            stamp: string;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listKnowledgeSources: {
    parameters: {
      query?: {
        cursor?: string;
        kind?: string;
        q?: string;
      };
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              kind: string;
              label: string;
              sourceId: string;
            }[];
            nextCursor: string | null;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  acceptAdminInvite: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          password: string;
          token: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getPlanAssessment: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            enough: boolean;
            finished: boolean;
            items: {
              lessonId: string;
              minutes: number;
              mode: string;
              title: string;
              versionId: string;
            }[];
            stats: {
              correct: number;
              evaluated: number;
              graded: number;
              lessons: number;
              missing: number;
              testedUnits: number;
              units: number;
            };
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getMyKnowledge: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              correct: number;
              distinctDays: number;
              label: string;
              lastOutcome: string;
              lastSeen: string;
              misses: number;
              nextReview: string;
              skill: string;
              stage: string;
              unitId: string;
            }[];
            testId: string | null;
            today: string;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getMyKnowledgeDetail: {
    parameters: {
      query?: never;
      header?: never;
      path: {
        unitId: string;
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              mode: string;
              outcome: string;
              skill: string;
              studyDate: string;
              title: string;
            }[];
            lessons: {
              lessonId: string;
              minutes: number;
              mode: string;
              title: string;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getLearningSetup: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            beginnerTargets: string[];
            free: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  completeLearningSetup: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          expectedStamp?: string;
          minutesPerDay?: number;
          /** @enum {string} */
          mode: 'Free' | 'Beginner';
          /** @enum {string} */
          targetLevel?: 'A1' | 'A2' | 'B1' | 'B2' | 'C1' | 'C2';
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getStudySettings: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            preferences: {
              /** @enum {string} */
              accent: 'US' | 'UK';
              allowFriendRequests: boolean;
              currentLevel: string | null;
              inRanking: boolean;
              minutesPerDay: number;
              stamp: string;
              targetLevel: string | null;
            };
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  saveStudySettings: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          /** @enum {string} */
          accent: 'US' | 'UK';
          allowFriendRequests: boolean;
          expectedStamp: string;
          inRanking: boolean;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listStudyRecommendations: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            today: {
              available: number;
              date: string;
              items: {
                label: string;
                lessonId: string;
                minutes: number;
                mode: string;
                reason: string;
                title: string;
                unitId: string;
              }[];
            };
            tomorrow: {
              available: number;
              date: string;
              items: {
                label: string;
                lessonId: string;
                minutes: number;
                mode: string;
                reason: string;
                title: string;
                unitId: string;
              }[];
            };
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  dismissStudyRecommendation: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path: {
        unitId: string;
      };
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': Record<string, never>;
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  getWorkspaceOptions: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            alternative: ('Teacher' | 'Learner') | null;
            stamp: string;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  switchWorkspace: {
    parameters: {
      query?: never;
      header: {
        'Idempotency-Key': string;
        'X-CSRF-TOKEN': string;
      };
      path?: never;
      cookie?: never;
    };
    requestBody: {
      content: {
        'application/json': {
          /** @enum {string} */
          destination: 'Teacher' | 'Learner';
          expectedStamp: string;
        };
      };
    };
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            saved: boolean;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listRemovedLearners: {
    parameters: {
      query?: {
        cursor?: string;
      };
      header?: never;
      path: {
        classId: string;
      };
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              displayName: string;
              learnerId: string;
              stamp: string;
            }[];
            nextCursor: string | null;
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
  listTeacherTopics: {
    parameters: {
      query?: never;
      header?: never;
      path?: never;
      cookie?: never;
    };
    requestBody?: never;
    responses: {
      /** @description Success */
      200: {
        headers: {
          [name: string]: unknown;
        };
        content: {
          'application/json': {
            items: {
              title: string;
              topicId: string;
            }[];
          };
        };
      };
      /** @description Problem details */
      default: {
        headers: {
          [name: string]: unknown;
        };
        content?: never;
      };
    };
  };
}
