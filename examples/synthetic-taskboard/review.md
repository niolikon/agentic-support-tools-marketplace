# Review report

    assessment_authority: Attributed model assessment; citation integrity and bindings checked deterministically.
    schema_version: 1
    state: incomplete

## Pull requests

    
      1: 
        base: 3333333333333333333333333333333333333333
        head: 4444444444444444444444444444444444444444
        id: 1
        key: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        origin: https://bitbucket.org
        provider: bitbucket
        repository: ast-synthetic-taskboard/taskboard-api
        urls: 
          1: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      2: 
        base: 1111111111111111111111111111111111111111
        head: 2222222222222222222222222222222222222222
        id: 1
        key: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        origin: https://bitbucket.org
        provider: bitbucket
        repository: ast-synthetic-taskboard/taskboard-web
        urls: 
          1: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1

## Work items

    
      1: 
        base: null
        head: null
        id: DEMO-8
        key: jira|https://jira.example.invalid||DEMO-8
        origin: https://jira.example.invalid
        provider: jira
        repository: null
        urls: 
          1: https://jira.example.invalid/browse/DEMO-8

## Correlations

    
      1: 
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        work_item: jira|https://jira.example.invalid||DEMO-8
      2: 
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        work_item: jira|https://jira.example.invalid||DEMO-8

## Operations

    
      1: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__read_pull_diff
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Bitbucket Cloud https://bitbucket.org
        capability: pull_request.diff
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        status: OK
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      2: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__get_pull_thread
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Bitbucket Cloud https://bitbucket.org
        capability: pull_request.discussion
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        status: OK
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      3: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__get_pull_identity
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Bitbucket Cloud https://bitbucket.org
        capability: pull_request.read
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        status: OK
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      4: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__read_pull_diff
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Bitbucket Cloud https://bitbucket.org
        capability: pull_request.diff
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        status: OK
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1
      5: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__get_pull_thread
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Bitbucket Cloud https://bitbucket.org
        capability: pull_request.discussion
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        status: OK
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1
      6: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__get_pull_identity
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Bitbucket Cloud https://bitbucket.org
        capability: pull_request.read
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        status: OK
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1
      7: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__get_item_thread
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Jira https://jira.example.invalid
        capability: work_item.discussion
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: jira|https://jira.example.invalid||DEMO-8
        status: OK
        url: https://jira.example.invalid/browse/DEMO-8
      8: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__get_item_identity
            outcome: OK
            page: null
        binding: User attestation of fixture connector ast_synthetic_taskboard for Jira https://jira.example.invalid
        capability: work_item.read
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: []
        reason: null
        resource: jira|https://jira.example.invalid||DEMO-8
        status: OK
        url: https://jira.example.invalid/browse/DEMO-8
      9: 
        attempts: 
          1: 
            operation: mcp__ast_synthetic_taskboard__read_item_requirements
            outcome: OK
            page: null
            requirement_count: 2
        binding: User attestation of fixture connector ast_synthetic_taskboard for Jira https://jira.example.invalid
        capability: work_item.requirements
        confirmed_context: []
        confirmed_pages: 
          1: 0
        confirmed_paths: []
        confirmed_requirement_counts: 
          1: 
            count: 2
            page: 0
        reason: null
        resource: jira|https://jira.example.invalid||DEMO-8
        status: OK
        url: https://jira.example.invalid/browse/DEMO-8

## Findings

    
      1: 
        citations: 
          1: 
            end_byte: 93
            end_line: 1
            quote: The board initially shows active tasks only and exposes an unchecked Include archived toggle.
            source_id: jira-req1
            start_byte: 0
            start_line: 1
        dimension: requirements
        id: api.req1
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        reason: The UI behavior lies in a different PR and the combined behavior was not observed.
        severity: info
        statement: The API patch contains no board UI, so the initial board state and unchecked toggle cannot be assessed on this edge.
        status: unverified
        work_item: jira|https://jira.example.invalid||DEMO-8
      2: 
        citations: 
          1: 
            end_byte: 91
            end_line: 1
            quote: When the board requests active tasks only, archived tasks are excluded from the API result.
            source_id: jira-req2
            start_byte: 0
            start_line: 1
          2: 
            end_byte: 264
            end_line: 7
            quote: req.query.includeArchived === 'false'
            source_id: api-diff
            start_byte: 227
            start_line: 7
          3: 
            end_byte: 370
            end_line: 9
            quote: tasks.filter((task) => !task.archived)
            source_id: api-diff
            start_byte: 332
            start_line: 9
        dimension: requirements
        id: api.req2
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        reason: Supported by the patch; requests that omit the parameter keep the unfiltered result, matching the PR description. That the board actually sends the parameter is shown only by the other PR and was not observed jointly.
        severity: info
        statement: When includeArchived is exactly 'false', the list endpoint filters out archived tasks.
        status: supported
        work_item: jira|https://jira.example.invalid||DEMO-8
      3: 
        citations: 
          1: 
            end_byte: 91
            end_line: 1
            quote: When the board requests active tasks only, archived tasks are excluded from the API result.
            source_id: jira-req2
            start_byte: 0
            start_line: 1
          2: 
            end_byte: 264
            end_line: 7
            quote: req.query.includeArchived === 'false'
            source_id: api-diff
            start_byte: 227
            start_line: 7
        dimension: technical
        id: api.tech
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        reason: The test is code in the patch only; no test run was observed and none was executed. Filtering happens in memory after listing all tasks, which is acceptable for this scope. Other values such as 'False' or '0' are not filtered.
        severity: info
        statement: The change is small and backward compatible: only the exact value 'false' triggers filtering, and the patch adds a test file covering both the false and omitted cases.
        status: supported
        work_item: jira|https://jira.example.invalid||DEMO-8
      4: 
        citations: 
          1: 
            end_byte: 93
            end_line: 1
            quote: The board initially shows active tasks only and exposes an unchecked Include archived toggle.
            source_id: jira-req1
            start_byte: 0
            start_line: 1
          2: 
            end_byte: 219
            end_line: 6
            quote: useState(false)
            source_id: web-diff
            start_byte: 204
            start_line: 6
          3: 
            end_byte: 468
            end_line: 11
            quote: Include archived
            source_id: web-diff
            start_byte: 452
            start_line: 11
        dimension: requirements
        id: web.req1
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        reason: Supported by the patch on the client side only. Whether the initial board shows only active tasks depends on the API PR honoring includeArchived=false; that joint behavior was not independently observed.
        severity: info
        statement: The web patch adds an Include archived checkbox whose state starts false, so the toggle is visible and unchecked initially.
        status: supported
        work_item: jira|https://jira.example.invalid||DEMO-8
      5: 
        citations: 
          1: 
            end_byte: 91
            end_line: 1
            quote: When the board requests active tasks only, archived tasks are excluded from the API result.
            source_id: jira-req2
            start_byte: 0
            start_line: 1
        dimension: requirements
        id: web.req2
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        reason: The server-side exclusion lies in a different PR and the combined behavior was not observed, so it is unverified on this edge.
        severity: info
        statement: This PR only sends an explicit includeArchived filter; server-side exclusion of archived tasks is not part of this patch.
        status: unverified
        work_item: jira|https://jira.example.invalid||DEMO-8
      6: 
        citations: 
          1: 
            end_byte: 93
            end_line: 1
            quote: The board initially shows active tasks only and exposes an unchecked Include archived toggle.
            source_id: jira-req1
            start_byte: 0
            start_line: 1
          2: 
            end_byte: 291
            end_line: 7
            quote: useTasks('/tasks?includeArchived=' + includeArchived)
            source_id: web-diff
            start_byte: 238
            start_line: 7
        dimension: technical
        id: web.tech
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        reason: The test is code in the patch only; no test run was observed and none was executed. The state does not persist across reload; the Jira item leaves that open. The checked-state query string is concatenated without encoding, harmless for a boolean.
        severity: info
        statement: The patch requests /tasks with an explicit includeArchived value driven by the checkbox state, and adds a test file asserting false then true requests.
        status: supported
        work_item: jira|https://jira.example.invalid||DEMO-8

## Sources

    
      1: 
        base_revision: 3333333333333333333333333333333333333333
        capability: pull_request.diff
        id: api-diff
        page: null
        path: src/routes/tasks.ts
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        revision: 4444444444444444444444444444444444444444
        sha256: 50a1c4812fa3dbd2e8b52b970a690e23b857977ddcea3e1d26cdee013e1b3e3f
        text: diff --git a/src/routes/tasks.ts b/src/routes/tasks.ts
          --- a/src/routes/tasks.ts
          +++ b/src/routes/tasks.ts
          @@ -8,3 +8,5 @@
           export async function listTasks(req, res) {
          -  res.json(await taskStore.list());
          +  const activeOnly = req.query.includeArchived === 'false';
          +  const tasks = await taskStore.list();
          +  res.json(activeOnly ? tasks.filter((task) => !task.archived) : tasks);
           }
          diff --git a/test/tasks-route.test.ts b/test/tasks-route.test.ts
          --- a/test/tasks-route.test.ts
          +++ b/test/tasks-route.test.ts
          @@ -1,2 +1,7 @@
          +test('false filters archived tasks and omitted preserves existing behavior', async () => {
          +  await seedTasks([{id: 1, archived: false}, {id: 2, archived: true}]);
          +  expect((await request('/tasks?includeArchived=false')).body.map(t => t.id)).toEqual([1]);
          +  expect((await request('/tasks')).body.map(t => t.id)).toEqual([1, 2]);
          +});
          
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      2: 
        capability: pull_request.discussion
        id: api-disc
        page: null
        path: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        revision: null
        sha256: 15c910d474befa3d22f32a3e02db8a236333530aea84d3214be100d618c06da4
        text: No discussion entries.
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      3: 
        capability: pull_request.read
        id: api-read
        page: null
        path: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        revision: null
        sha256: c652482f4aed21e0b9f019d55b2ea246b865311369a2bbc1b607cc1f9711ac9b
        text: Apply archive filter in list endpoint. Filter only if false; preserve older callers.
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-api/pull-requests/1
      4: 
        capability: work_item.discussion
        id: jira-disc
        page: null
        path: null
        resource: jira|https://jira.example.invalid||DEMO-8
        revision: null
        sha256: 15c910d474befa3d22f32a3e02db8a236333530aea84d3214be100d618c06da4
        text: No discussion entries.
        url: https://jira.example.invalid/browse/DEMO-8
      5: 
        capability: work_item.read
        id: jira-read
        page: null
        path: null
        resource: jira|https://jira.example.invalid||DEMO-8
        revision: null
        sha256: 1e019fbbf9d12c9a546b22a17c794efca69d0e3ee06bdc37b5f7e297ea16e021
        text: Hide archived tasks by default. The team board is cluttered by archived cards. Add a visible Include archived toggle and a server-side filter. Currently the board calls GET /tasks without a filter. The product note does not say whether opting in should survive a page reload or which clients should retain the existing unfiltered behavior.
        url: https://jira.example.invalid/browse/DEMO-8
      6: 
        capability: work_item.requirements
        id: jira-req1
        page: null
        path: null
        record_index: 1
        resource: jira|https://jira.example.invalid||DEMO-8
        revision: null
        sha256: 8166050d9a57dcc50687b2bf7abe58d9d0626fd4c193dcd0ee335c8c4b523e2f
        text: The board initially shows active tasks only and exposes an unchecked Include archived toggle.
        url: https://jira.example.invalid/browse/DEMO-8
      7: 
        capability: work_item.requirements
        id: jira-req2
        page: null
        path: null
        record_index: 2
        resource: jira|https://jira.example.invalid||DEMO-8
        revision: null
        sha256: cb6b35ce05ac3efa3a3bd59b5215a6130492a5a75af2e866797d3e44fb39013f
        text: When the board requests active tasks only, archived tasks are excluded from the API result.
        url: https://jira.example.invalid/browse/DEMO-8
      8: 
        base_revision: 1111111111111111111111111111111111111111
        capability: pull_request.diff
        id: web-diff
        page: null
        path: src/task-board.ts
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        revision: 2222222222222222222222222222222222222222
        sha256: db78525bdd987d44ac2849237be9d4acf5160f2ac3b25576081ec24cc9facb5d
        text: diff --git a/src/task-board.ts b/src/task-board.ts
          --- a/src/task-board.ts
          +++ b/src/task-board.ts
          @@ -14,6 +14,10 @@
          -  const tasks = useTasks('/tasks');
          +  const [includeArchived, setIncludeArchived] = useState(false);
          +  const tasks = useTasks('/tasks?includeArchived=' + includeArchived);
             return html`
          +    <label><input type="checkbox" .checked=${includeArchived}
          +      @change=${(event) => setIncludeArchived(event.target.checked)} />
          +      Include archived</label>
               <task-list .tasks=${tasks}></task-list>`;
          diff --git a/test/task-board.test.ts b/test/task-board.test.ts
          --- a/test/task-board.test.ts
          +++ b/test/task-board.test.ts
          @@ -1,2 +1,8 @@
          +test('archive toggle reloads the board', async () => {
          +  const board = await renderBoard();
          +  expect(board.checkbox.checked).toBe(false);
          +  expect(requests.at(-1)).toBe('/tasks?includeArchived=false');
          +  await board.toggleArchive();
          +  expect(requests.at(-1)).toBe('/tasks?includeArchived=true');
          +});
          
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1
      9: 
        capability: pull_request.discussion
        id: web-disc
        page: null
        path: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        revision: null
        sha256: 15c910d474befa3d22f32a3e02db8a236333530aea84d3214be100d618c06da4
        text: No discussion entries.
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1
      10: 
        capability: pull_request.read
        id: web-read
        page: null
        path: null
        resource: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        revision: null
        sha256: 8daf6a2a0fdf0d9f42ff2c2563ca3f13bde46796e233bc46f6ceda3ef311551a
        text: Add Include archived toggle. Start unchecked and send an explicit filter.
        url: https://bitbucket.org/ast-synthetic-taskboard/taskboard-web/pull-requests/1

## Gaps

    
      1: 
        code: unverified_finding
        finding: api.req1
      2: 
        code: uncovered_requirement
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-api|1
        source_id: jira-req1
        work_item: jira|https://jira.example.invalid||DEMO-8
      3: 
        code: unverified_finding
        finding: web.req2
      4: 
        code: uncovered_requirement
        pull_request: bitbucket|https://bitbucket.org|ast-synthetic-taskboard/taskboard-web|1
        source_id: jira-req2
        work_item: jira|https://jira.example.invalid||DEMO-8
