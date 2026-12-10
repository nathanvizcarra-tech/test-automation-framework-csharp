// Example pipeline for web and API suites. Needs the .NET 10 SDK on the agent and the MSTest plugin for the results.
pipeline {
    agent any

    parameters {
        choice(name: 'TEST_SUITE', choices: ['unit', 'demo-api', 'demo-web', 'sample-api', 'sample-web'], description: 'File in Suites')
        choice(name: 'BROWSER_NAME', choices: ['chrome (headless)', 'firefox (headless)', 'edge (headless)', 'safari'], description: 'Browser of web suites')
        string(name: 'RETRY', defaultValue: '0', description: 'How often to run a failed test again')
    }

    environment {
        AUTOMATION_browserName = "${params.BROWSER_NAME}"
        AUTOMATION_maxRetry = "${params.RETRY}"
    }

    stages {
        stage('Run tests') {
            steps {
                script {
                    def command = "dotnet test -s tests/TestAutomation.Tests/Suites/${params.TEST_SUITE}.runsettings --logger trx --results-directory TestResults"
                    if (isUnix()) {
                        sh command
                    } else {
                        bat command
                    }
                }
            }
        }
    }

    post {
        always {
            mstest testResultsFile: 'TestResults/*.trx', failOnError: false
            archiveArtifacts artifacts: 'test-output/**, Screenshot/**', allowEmptyArchive: true
        }
    }
}
